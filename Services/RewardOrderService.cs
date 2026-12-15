using EcoLink.Constants;
using EcoLink.Models;
using EcoLink.Models.Enums;
using EcoLink.Repositories.Interfaces;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Products;
using EcoLink.ViewModels.RewardOrders;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EcoLink.Services;

// طلبات الجوائز — القواعد مؤكدة من يزن 2026-12-15:
// مسؤول الفرع بيطلب (كمية) ← النقاط والمخزون بينحجزوا فوراً ← Pending
//   ← مسؤول الفرع بيلغي (Pending بس) ← Cancelled + Refund + المخزون برجع
//   ← المصنع بيرفض مع سبب إجباري ← Rejected + Refund + المخزون برجع
//   ← المصنع بيوافق ← Approved ← بيعيّن سائق ← OutForDelivery ← السائق بيكبس Delivered ← Delivered
// السائق مهمة وحدة بأي وقت (جمع أو توصيل)
public class RewardOrderService : IRewardOrderService
{
    private const int MaxQuantity = 100;

    private readonly IUnitOfWork _uow;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IPickupService _pickupService;

    public RewardOrderService(IUnitOfWork uow, UserManager<ApplicationUser> userManager, IPickupService pickupService)
    {
        _uow = uow;
        _userManager = userManager;
        _pickupService = pickupService;   // قائمة السواقين الفاضيين (نفس شروط الجمع)
    }

    // ───────────────────────── مسؤول الفرع ─────────────────────────

    public async Task<CatalogPageModel?> GetCatalogAsync(int branchAdminUserId)
    {
        var branchId = await GetBranchIdOfAsync(branchAdminUserId);
        if (branchId is null)
            return null;

        var branch = await _uow.Branches.GetByIdAsync(branchId.Value);
        var wallet = (await _uow.Wallets.FindAsync(w => w.BranchId == branchId)).FirstOrDefault();

        // المخفي ما بيطلع، والكمية صفر بتطلع "Out of stock"
        var products = await _uow.FactoryProducts.FindAsync(p => p.IsActive);
        var factoryNames = (await _uow.Factories.GetAllAsync()).ToDictionary(f => f.Id, f => f.Name);

        return new CatalogPageModel
        {
            BranchName = branch?.Name ?? "—",
            Balance = wallet?.Balance ?? 0,
            Products = products
                .Select(p => new ProductListItemModel
                {
                    Id = p.Id,
                    FactoryName = factoryNames.GetValueOrDefault(p.FactoryId) ?? "—",
                    Name = p.Name,
                    Description = p.Description,
                    ImageUrl = p.ImageUrl,
                    PointsCost = p.PointsCost,
                    StockQuantity = p.StockQuantity,
                    IsActive = p.IsActive
                })
                .OrderBy(p => p.FactoryName)
                .ThenBy(p => p.Name)
                .ToList()
        };
    }

    public async Task<ServiceResult> PlaceOrderAsync(int branchAdminUserId, int productId, int quantity)
    {
        if (quantity < 1 || quantity > MaxQuantity)
            return ServiceResult.Fail($"Quantity must be between 1 and {MaxQuantity}.");

        var branchId = await GetBranchIdOfAsync(branchAdminUserId);
        if (branchId is null)
            return ServiceResult.Fail("Your account isn't linked to a branch.");

        var product = await _uow.FactoryProducts.GetByIdAsync(productId);   // tracked
        if (product is null || !product.IsActive)
            return ServiceResult.Fail("This product isn't available.");

        if (product.StockQuantity < quantity)
            return ServiceResult.Fail(product.StockQuantity == 0
                ? "This product is out of stock."
                : $"Only {product.StockQuantity} left in stock.");

        var wallet = (await _uow.Wallets.FindAsync(w => w.BranchId == branchId)).FirstOrDefault();
        if (wallet is null)
            return ServiceResult.Fail("The branch wallet wasn't found. Contact the system admin.");

        var cost = product.PointsCost * quantity;   // snapshot: السعر وقت الطلب
        if (wallet.Balance < cost)
            return ServiceResult.Fail($"Not enough points. This order needs {cost:N0}, your balance is {wallet.Balance:N0}.");

        var order = new RewardOrder
        {
            BranchId = branchId.Value,
            RequestedByEmployeeId = branchAdminUserId,
            ProductId = product.Id,
            Quantity = quantity,
            PointsSpent = cost,
            Status = RewardOrderStatus.Pending
        };

        // 1) الطلب  2) المخزون  3) المحفظة + حركة Spent — كلهم بحفظة وحدة
        await _uow.RewardOrders.AddAsync(order);

        product.StockQuantity -= quantity;

        wallet.Balance -= cost;
        _uow.Wallets.Update(wallet);   // من FindAsync ← لازم Update

        await _uow.WalletTransactions.AddAsync(new WalletTransaction
        {
            WalletId = wallet.Id,
            Amount = cost,                         // موجب دايماً، الإشارة من النوع
            Type = WalletTransactionType.Spent,
            RewardOrder = order                    // الـ Id لسا مش موجود، EF بيربطهم
        });

        await _uow.CompleteAsync();
        return ServiceResult.Success();
    }

    public async Task<IReadOnlyList<RewardOrderListItemModel>> GetBranchOrdersAsync(
        int branchAdminUserId, RewardOrderStatus? status)
    {
        var branchId = await GetBranchIdOfAsync(branchAdminUserId);
        if (branchId is null)
            return new List<RewardOrderListItemModel>();

        var orders = status is null
            ? await _uow.RewardOrders.FindAsync(o => o.BranchId == branchId)
            : await _uow.RewardOrders.FindAsync(o => o.BranchId == branchId && o.Status == status);

        return await MapToListAsync(orders);
    }

    // إلغاء: Pending بس ← النقاط والمخزون بيرجعوا
    public async Task<ServiceResult> CancelAsync(int branchAdminUserId, int orderId)
    {
        var branchId = await GetBranchIdOfAsync(branchAdminUserId);
        if (branchId is null)
            return ServiceResult.Fail("Your account isn't linked to a branch.");

        var order = await _uow.RewardOrders.GetByIdAsync(orderId);
        if (order is null || order.BranchId != branchId)
            return ServiceResult.Fail("Order not found.");

        if (order.Status != RewardOrderStatus.Pending)
            return ServiceResult.Fail("Only pending orders can be cancelled.");

        order.Status = RewardOrderStatus.Cancelled;

        var refund = await RefundAsync(order);
        if (!refund.Succeeded)
            return refund;

        await _uow.CompleteAsync();
        return ServiceResult.Success();
    }

    // ───────────────────────── المصنع ─────────────────────────

    public async Task<IReadOnlyList<RewardOrderListItemModel>> GetFactoryOrdersAsync(
        int factoryUserId, RewardOrderStatus? status)
    {
        var factoryId = await GetFactoryIdOfAsync(factoryUserId);
        if (factoryId is null)
            return new List<RewardOrderListItemModel>();

        // الطلب ما فيه FactoryId، بنوصله عن طريق منتجات المصنع
        var productIds = (await _uow.FactoryProducts.FindAsync(p => p.FactoryId == factoryId))
            .Select(p => p.Id)
            .ToList();

        var orders = status is null
            ? await _uow.RewardOrders.FindAsync(o => productIds.Contains(o.ProductId))
            : await _uow.RewardOrders.FindAsync(o => productIds.Contains(o.ProductId) && o.Status == status);

        return await MapToListAsync(orders);
    }

    public async Task<ServiceResult> ApproveAsync(int factoryUserId, int orderId)
    {
        var order = await GetFactoryOrderAsync(factoryUserId, orderId);
        if (order is null)
            return ServiceResult.Fail("Order not found.");

        if (order.Status != RewardOrderStatus.Pending)
            return ServiceResult.Fail("Only pending orders can be approved.");

        order.Status = RewardOrderStatus.Approved;
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    // رفض: سبب إجباري ← النقاط والمخزون بيرجعوا
    public async Task<ServiceResult> RejectAsync(int factoryUserId, int orderId, string? reason)
    {
        reason = reason?.Trim();

        if (string.IsNullOrEmpty(reason))
            return ServiceResult.Fail("Please write why you're rejecting this order.");

        if (reason.Length > 500)
            return ServiceResult.Fail("The reason can't be longer than 500 characters.");

        var order = await GetFactoryOrderAsync(factoryUserId, orderId);
        if (order is null)
            return ServiceResult.Fail("Order not found.");

        if (order.Status != RewardOrderStatus.Pending)
            return ServiceResult.Fail("Only pending orders can be rejected.");

        order.Status = RewardOrderStatus.Rejected;
        order.RejectReason = reason;

        var refund = await RefundAsync(order);
        if (!refund.Succeeded)
            return refund;

        await _uow.CompleteAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> AssignDriverAsync(int factoryUserId, int orderId, int driverUserId)
    {
        var order = await GetFactoryOrderAsync(factoryUserId, orderId);
        if (order is null)
            return ServiceResult.Fail("Order not found.");

        if (order.Status != RewardOrderStatus.Approved)
            return ServiceResult.Fail("Only approved orders can be sent out.");

        // نفس شروط الجمع: تابع للمصنع + مش مقفول + On duty + مش مشغول (لا جمع ولا توصيل)
        var available = await _pickupService.GetAvailableDriversAsync(factoryUserId);
        if (!available.Any(d => d.Id == driverUserId))
            return ServiceResult.Fail("This driver isn't available. Pick another one.");

        order.DriverId = driverUserId;
        order.Status = RewardOrderStatus.OutForDelivery;
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    // ───────────────────────── السائق ─────────────────────────

    public async Task<DeliveryTaskModel?> GetDriverDeliveryAsync(int driverUserId)
    {
        var order = (await _uow.RewardOrders.FindAsync(o =>
                o.DriverId == driverUserId && o.Status == RewardOrderStatus.OutForDelivery))
            .FirstOrDefault();

        if (order is null)
            return null;

        var branch = await _uow.Branches.GetByIdAsync(order.BranchId);
        var product = await _uow.FactoryProducts.GetByIdAsync(order.ProductId);

        return new DeliveryTaskModel
        {
            Id = order.Id,
            BranchName = branch?.Name ?? "—",
            BranchAddress = branch?.Address,
            ProductName = product?.Name ?? "—",
            Quantity = order.Quantity
        };
    }

    public async Task<ServiceResult> DeliverAsync(int driverUserId, int orderId)
    {
        var order = await _uow.RewardOrders.GetByIdAsync(orderId);
        if (order is null || order.DriverId != driverUserId)
            return ServiceResult.Fail("Task not found.");

        if (order.Status != RewardOrderStatus.OutForDelivery)
            return ServiceResult.Fail("This task is no longer active.");

        order.Status = RewardOrderStatus.Delivered;
        order.DeliveredDate = DateTime.UtcNow;
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    // ───────────────────────── الأدمن ─────────────────────────

    public async Task<IReadOnlyList<RewardOrderListItemModel>> GetAllAsync(RewardOrderStatus? status)
    {
        var orders = status is null
            ? await _uow.RewardOrders.GetAllAsync()
            : await _uow.RewardOrders.FindAsync(o => o.Status == status);

        return await MapToListAsync(orders);
    }

    // ───────────────────────── Helpers ─────────────────────────

    // النقاط ترجع للمحفظة (حركة Refund) + الكمية ترجع للمخزون. الحفظ على اللي بيناديها
    private async Task<ServiceResult> RefundAsync(RewardOrder order)
    {
        var wallet = (await _uow.Wallets.FindAsync(w => w.BranchId == order.BranchId)).FirstOrDefault();
        if (wallet is null)
            return ServiceResult.Fail("The branch wallet wasn't found. Contact the system admin.");

        wallet.Balance += order.PointsSpent;
        _uow.Wallets.Update(wallet);

        await _uow.WalletTransactions.AddAsync(new WalletTransaction
        {
            WalletId = wallet.Id,
            Amount = order.PointsSpent,
            Type = WalletTransactionType.Refund,
            RewardOrderId = order.Id
        });

        var product = await _uow.FactoryProducts.GetByIdAsync(order.ProductId);
        if (product is not null)
            product.StockQuantity += order.Quantity;

        return ServiceResult.Success();
    }

    // رقم الفرع لحساب BranchAdmin (من الداتابيس)، أو null
    private async Task<int?> GetBranchIdOfAsync(int userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user?.BranchId is not int branchId)
            return null;

        return await _userManager.IsInRoleAsync(user, AppRoles.BranchAdmin) ? branchId : null;
    }

    // رقم المصنع لحساب Factory (من الداتابيس)، أو null
    private async Task<int?> GetFactoryIdOfAsync(int userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user?.FactoryId is not int factoryId)
            return null;

        return await _userManager.IsInRoleAsync(user, AppRoles.Factory) ? factoryId : null;
    }

    // الطلب tracked، بس إذا منتجه تابع لمصنع هالحساب (غير هيك = مش موجود)
    private async Task<RewardOrder?> GetFactoryOrderAsync(int factoryUserId, int orderId)
    {
        var factoryId = await GetFactoryIdOfAsync(factoryUserId);
        if (factoryId is null)
            return null;

        var order = await _uow.RewardOrders.GetByIdAsync(orderId);
        if (order is null)
            return null;

        var product = await _uow.FactoryProducts.GetByIdAsync(order.ProductId);
        return product?.FactoryId == factoryId ? order : null;
    }

    // طلبات ← سطور (كل الأسماء بدفعة وحدة). المفتوح أول، بعدين الأحدث
    private async Task<IReadOnlyList<RewardOrderListItemModel>> MapToListAsync(IReadOnlyList<RewardOrder> orders)
    {
        if (orders.Count == 0)
            return new List<RewardOrderListItemModel>();

        var productIds = orders.Select(o => o.ProductId).Distinct().ToList();
        var products = (await _uow.FactoryProducts.FindAsync(p => productIds.Contains(p.Id))).ToDictionary(p => p.Id);
        var factoryNames = (await _uow.Factories.GetAllAsync()).ToDictionary(f => f.Id, f => f.Name);
        var branchNames = (await _uow.Branches.GetAllAsync()).ToDictionary(b => b.Id, b => b.Name);

        var driverIds = orders.Where(o => o.DriverId != null).Select(o => o.DriverId!.Value).Distinct().ToList();
        var driverNames = await _userManager.Users
            .Where(u => driverIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName);

        static int Rank(RewardOrderStatus s) => s switch
        {
            RewardOrderStatus.Pending => 0,
            RewardOrderStatus.Approved => 1,
            RewardOrderStatus.OutForDelivery => 2,
            _ => 3
        };

        return orders
            .Select(o =>
            {
                var product = products.GetValueOrDefault(o.ProductId);
                return new RewardOrderListItemModel
                {
                    Id = o.Id,
                    OrderedAt = o.CreatedAt,
                    BranchName = branchNames.GetValueOrDefault(o.BranchId) ?? "—",
                    FactoryName = product is null ? "—" : factoryNames.GetValueOrDefault(product.FactoryId) ?? "—",
                    ProductName = product?.Name ?? "—",
                    Quantity = o.Quantity,
                    PointsSpent = o.PointsSpent,
                    Status = o.Status,
                    DriverName = o.DriverId is int did ? driverNames.GetValueOrDefault(did) : null,
                    RejectReason = o.RejectReason,
                    DeliveredDate = o.DeliveredDate
                };
            })
            .OrderBy(o => Rank(o.Status))
            .ThenByDescending(o => o.OrderedAt)
            .ToList();
    }
}
