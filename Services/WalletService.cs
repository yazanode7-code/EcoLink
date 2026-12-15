using EcoLink.Constants;
using EcoLink.Models;
using EcoLink.Models.Enums;
using EcoLink.Repositories.Interfaces;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Wallets;
using Microsoft.AspNetCore.Identity;

namespace EcoLink.Services;

// محفظة الفرع (قراءة بس هون):
// - النقاط بتنزل من الـ PickupService لما السائق يكبس Collected (Earned)
// - الصرف والاسترجاع (Spent / Refund) بيجوا مع طلبات الجوائز (الخطوة 9)
public class WalletService : IWalletService
{
    private readonly IUnitOfWork _uow;
    private readonly UserManager<ApplicationUser> _userManager;

    public WalletService(IUnitOfWork uow, UserManager<ApplicationUser> userManager)
    {
        _uow = uow;
        _userManager = userManager;
    }

    // مسؤول الفرع: محفظة فرعه (الفرع من الداتابيس، مش من الرابط)
    public async Task<BranchWalletModel?> GetBranchWalletAsync(int branchAdminUserId)
    {
        var branchId = await GetBranchIdOfAsync(branchAdminUserId);
        if (branchId is null)
            return null;

        return await BuildWalletAsync(branchId.Value);
    }

    // الأدمن: أي فرع
    public async Task<BranchWalletModel?> GetWalletByBranchIdAsync(int branchId)
    {
        return await BuildWalletAsync(branchId);
    }
    // ───────────────────────── Helpers ─────────────────────────



    // نفس الصفحة للاثنين: الرصيد + السجل لفرع معيّن
    private async Task<BranchWalletModel?> BuildWalletAsync(int branchId)
    {
        var branch = await _uow.Branches.GetByIdAsync(branchId);
        if (branch is null)
            return null;

        var wallet = (await _uow.Wallets.FindAsync(w => w.BranchId == branchId)).FirstOrDefault();
        if (wallet is null)
            return null;

        var transactions = await _uow.WalletTransactions.FindAsync(t => t.WalletId == wallet.Id);

        return new BranchWalletModel
        {
            BranchName = branch.Name,
            Balance = wallet.Balance,
            Transactions = await MapTransactionsAsync(transactions)
        };
    }





    // رقم الفرع لحساب BranchAdmin (من الداتابيس)، أو null
    private async Task<int?> GetBranchIdOfAsync(int userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user?.BranchId is not int branchId)
            return null;

        return await _userManager.IsInRoleAsync(user, AppRoles.BranchAdmin) ? branchId : null;
    }

    // حركات ← سطور (التفاصيل بنجيبها بدفعات: طلبات الجمع، الحاويات، المواد، الجوائز، المنتجات)
    private async Task<IReadOnlyList<WalletTransactionItemModel>> MapTransactionsAsync(
        IReadOnlyList<WalletTransaction> transactions)
    {
        if (transactions.Count == 0)
            return new List<WalletTransactionItemModel>();

        // ── طلبات الجمع: المادة + المكان ──
        var pickupIds = transactions
            .Where(t => t.PickupRequestId != null)
            .Select(t => t.PickupRequestId!.Value)
            .Distinct()
            .ToList();

        var pickupDetails = new Dictionary<int, string>();
        if (pickupIds.Count > 0)
        {
            var pickups = await _uow.PickupRequests.FindAsync(p => pickupIds.Contains(p.Id));
            var binIds = pickups.Select(p => p.BinId).Distinct().ToList();
            var bins = (await _uow.Bins.FindAsync(b => binIds.Contains(b.Id))).ToDictionary(b => b.Id);
            var materialNames = (await _uow.MaterialTypes.GetAllAsync()).ToDictionary(m => m.Id, m => m.Name);

            foreach (var p in pickups)
            {
                var bin = bins.GetValueOrDefault(p.BinId);
                var material = bin is null ? "—" : materialNames.GetValueOrDefault(bin.MaterialTypeId) ?? "—";
                pickupDetails[p.Id] = bin is null
                    ? $"Pickup: {material}"
                    : $"Pickup: {material} ({bin.LocationDescription})";
            }
        }

        // ── طلبات الجوائز: المنتج × الكمية (رح تشتغل لما نعمل الخطوة 9) ──
        var orderIds = transactions
            .Where(t => t.RewardOrderId != null)
            .Select(t => t.RewardOrderId!.Value)
            .Distinct()
            .ToList();

        var orderDetails = new Dictionary<int, string>();
        if (orderIds.Count > 0)
        {
            var orders = await _uow.RewardOrders.FindAsync(o => orderIds.Contains(o.Id));
            var productIds = orders.Select(o => o.ProductId).Distinct().ToList();
            var productNames = (await _uow.FactoryProducts.FindAsync(fp => productIds.Contains(fp.Id)))
                .ToDictionary(fp => fp.Id, fp => fp.Name);

            foreach (var o in orders)
            {
                var product = productNames.GetValueOrDefault(o.ProductId) ?? "—";
                orderDetails[o.Id] = $"Reward: {product} × {o.Quantity}";
            }
        }

        return transactions
            .OrderByDescending(t => t.CreatedAt)
            .Select(t => new WalletTransactionItemModel
            {
                Date = t.CreatedAt,
                Type = t.Type,
                Amount = t.Amount,
                Details = t.PickupRequestId is int pid
                    ? pickupDetails.GetValueOrDefault(pid) ?? "Pickup"
                    : t.RewardOrderId is int oid
                        ? orderDetails.GetValueOrDefault(oid) ?? "Reward"
                        : "—"
            })
            .ToList();
    }
}