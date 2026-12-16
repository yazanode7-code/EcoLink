using EcoLink.Constants;
using EcoLink.Models;
using EcoLink.Models.Enums;
using EcoLink.Repositories.Interfaces;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Common;
using EcoLink.ViewModels.Pickups;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EcoLink.Settings;
using Microsoft.Extensions.Options;

namespace EcoLink.Services;

// رحلة طلب الجمع (القواعد مؤكدة من يزن 2026-12-13):
// الموظف بيبلّغ ← Pending ← المصنع بيعيّن سائق ← Assigned ← السائق بيكبس Collected ← Completed
// السائق بيرجّع مع سبب ← Pending  |  مسؤول الفرع بيلغي (قبل Completed) ← Cancelled
// مين بيشوف: المصنع طلباته، السائق مهمته، مسؤول الفرع طلبات فرعه، الأدمن الكل
public class PickupService : IPickupService
{
    private readonly IUnitOfWork _uow;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly BinSettings _binSettings;

    public PickupService(IUnitOfWork uow, UserManager<ApplicationUser> userManager, IOptions<BinSettings> binSettings)
    {
        _uow = uow;
        _userManager = userManager;
        _binSettings = binSettings.Value;   // الحجم الموحّد من appsettings (60 كيلو)
    }

    // ───────────────────────── 6A: الموظف بيبلّغ ─────────────────────────

    public async Task<ReportBinModel> GetReportPageAsync(int employeeId, string code)
    {
        var check = await CheckBinForReportAsync(employeeId, code);

        var model = new ReportBinModel { Code = code, State = check.State };

        // التفاصيل بتطلع بس إذا الحاوية من فرعه
        if (check.Bin is not null)
        {
            var branch = await _uow.Branches.GetByIdAsync(check.Bin.BranchId);
            model.BranchName = branch?.Name ?? "—";
            model.MaterialName = check.Material?.Name ?? "—";
            model.LocationDescription = check.Bin.LocationDescription;
        }

        return model;
    }

    public async Task<ServiceResult> ReportAsync(int employeeId, string code)
    {
        // نفس الفحص مرة تانية: ممكن الحالة تغيّرت من لما فتح الصفحة
        var check = await CheckBinForReportAsync(employeeId, code);

        switch (check.State)
        {
            case ReportBinState.AlreadyReported:
                return ServiceResult.Fail("This bin has already been reported. The factory is on it.");
            case ReportBinState.OutOfService:
                return ServiceResult.Fail("This bin is out of service.");
            case ReportBinState.NotAvailable:
                return ServiceResult.Fail("This bin isn't available.");
        }

        // tracked عشان نغيّر حالتها
        var bin = await _uow.Bins.GetByIdAsync(check.Bin!.Id);
        if (bin is null)
            return ServiceResult.Fail("This bin isn't available.");

        var pickup = new PickupRequest
        {
            BinId = bin.Id,
            ReportedByEmployeeId = employeeId,
            FactoryId = check.Material!.FactoryId,   // snapshot: مصنع المادة وقت البلاغ
            Status = PickupStatus.Pending
        };

        bin.Status = BinStatus.PickupRequested;

        await _uow.PickupRequests.AddAsync(pickup);
        await _uow.CompleteAsync();   // الطلب + حالة الحاوية بحفظة وحدة

        return ServiceResult.Success();
    }

    // ───────────────────────── 6B: المصنع ─────────────────────────

    public async Task<IReadOnlyList<FactoryPickupListItemModel>> GetFactoryPickupsAsync(
        int factoryUserId, PickupStatus? status)
    {
        var factoryId = await GetFactoryIdOfAsync(factoryUserId);
        if (factoryId is null)
            return new List<FactoryPickupListItemModel>();

        var pickups = status is null
            ? await _uow.PickupRequests.FindAsync(p => p.FactoryId == factoryId)
            : await _uow.PickupRequests.FindAsync(p => p.FactoryId == factoryId && p.Status == status);

        return await MapToListAsync(pickups);
    }

    public async Task<IReadOnlyList<LookupItemModel>> GetAvailableDriversAsync(int factoryUserId)
    {
        var factoryId = await GetFactoryIdOfAsync(factoryUserId);
        if (factoryId is null)
            return new List<LookupItemModel>();

        var drivers = await GetEligibleDriversAsync(factoryId.Value);

        return drivers
            .OrderBy(d => d.FullName)
            .Select(d => new LookupItemModel { Id = d.Id, Name = d.FullName })
            .ToList();
    }

    public async Task<ServiceResult> AssignDriverAsync(int factoryUserId, int pickupId, int driverUserId)
    {
        var factoryId = await GetFactoryIdOfAsync(factoryUserId);
        if (factoryId is null)
            return ServiceResult.Fail("Your account isn't linked to a factory.");

        var pickup = await _uow.PickupRequests.GetByIdAsync(pickupId);
        if (pickup is null || pickup.FactoryId != factoryId)
            return ServiceResult.Fail("Pickup request not found.");

        if (pickup.Status != PickupStatus.Pending)
            return ServiceResult.Fail("Only pending requests can be assigned.");

        // نفس شروط القائمة، بنعيدها هون لأنه الوضع ممكن تغيّر (أو حدا لعب بالفورم)
        var eligible = await GetEligibleDriversAsync(factoryId.Value);
        if (!eligible.Any(d => d.Id == driverUserId))
            return ServiceResult.Fail("This driver isn't available. Pick another one.");

        pickup.DriverId = driverUserId;
        pickup.Status = PickupStatus.Assigned;
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    // ───────────────────────── 6C: السائق ─────────────────────────

    // مهمته الحالية (طلب Assigned إله)، أو null إذا فاضي
    public async Task<DriverTaskModel?> GetDriverTaskAsync(int driverUserId)
    {
        var pickup = (await _uow.PickupRequests.FindAsync(p =>
                p.DriverId == driverUserId && p.Status == PickupStatus.Assigned))
            .FirstOrDefault();

        if (pickup is null)
            return null;

        var bin = await _uow.Bins.GetByIdAsync(pickup.BinId);
        var branch = bin is null ? null : await _uow.Branches.GetByIdAsync(bin.BranchId);
        var material = bin is null ? null : await _uow.MaterialTypes.GetByIdAsync(bin.MaterialTypeId);

        return new DriverTaskModel
        {
            Id = pickup.Id,
            ReportedAt = pickup.CreatedAt,
            BranchName = branch?.Name ?? "—",
            LocationDescription = bin?.LocationDescription ?? "—",
            MaterialName = material?.Name ?? "—",
            Points = material?.PointsPerPickup ?? 0
        };
    }

    // Collected: الطلب بيخلص + النقاط بتنزل بمحفظة الفرع + الحاوية بترجع Available
    public async Task<ServiceResult> CollectAsync(int driverUserId, int pickupId)
    {
        var pickup = await _uow.PickupRequests.GetByIdAsync(pickupId);

        // لازم يكون إله، ولسا Assigned (ممكن مسؤول الفرع لغاه بهالوقت)
        if (pickup is null || pickup.DriverId != driverUserId)
            return ServiceResult.Fail("Task not found.");

        if (pickup.Status != PickupStatus.Assigned)
            return ServiceResult.Fail("This task is no longer active.");

        var bin = await _uow.Bins.GetByIdAsync(pickup.BinId);
        if (bin is null)
            return ServiceResult.Fail("The bin of this task wasn't found.");

        var material = await _uow.MaterialTypes.GetByIdAsync(bin.MaterialTypeId);
        if (material is null || material.PointsPerPickup < 1)
            return ServiceResult.Fail("This material has no points set. Contact the system admin.");

        // FindAsync = AsNoTracking ← لازم Update() تحت
        var wallet = (await _uow.Wallets.FindAsync(w => w.BranchId == bin.BranchId)).FirstOrDefault();
        if (wallet is null)
            return ServiceResult.Fail("The branch wallet wasn't found. Contact the system admin.");

        var points = material.PointsPerPickup;

        // 1) الطلب (snapshots: النقاط والوزن وقت الجمع)
        pickup.Status = PickupStatus.Completed;
        pickup.PointsEarned = points;
        pickup.WeightKg = _binSettings.CapacityKg;
        pickup.CompletedDate = DateTime.UtcNow;

        // 2) المحفظة + حركة Earned مربوطة بالطلب
        wallet.Balance += points;
        _uow.Wallets.Update(wallet);

        await _uow.WalletTransactions.AddAsync(new WalletTransaction
        {
            WalletId = wallet.Id,
            Amount = points,
            Type = WalletTransactionType.Earned,
            PickupRequestId = pickup.Id
        });

        // 3) الحاوية فاضية وجاهزة
        bin.Status = BinStatus.Available;

        // كل التغييرات بحفظة وحدة = Transaction وحدة (يا بينحفظوا كلهم يا ولا إشي)
        try
        {
            await _uow.CompleteAsync();
        }
        catch (DbUpdateException)
        {
            // ضغطتين ورا بعض: الـ Unique Index على PickupRequestId بيمنع النقاط تنزل مرتين
            return ServiceResult.Fail("This task was already collected.");
        }

        return ServiceResult.Success();
    }

    // Return: السائق بيرجّع المهمة مع سبب إجباري ← Pending، والمصنع بيشوف السبب
    public async Task<ServiceResult> ReturnAsync(int driverUserId, int pickupId, string? reason)
    {
        reason = reason?.Trim();

        if (string.IsNullOrEmpty(reason))
            return ServiceResult.Fail("Please write why you're returning this task.");

        if (reason.Length > 500)
            return ServiceResult.Fail("The reason can't be longer than 500 characters.");

        var pickup = await _uow.PickupRequests.GetByIdAsync(pickupId);
        if (pickup is null || pickup.DriverId != driverUserId)
            return ServiceResult.Fail("Task not found.");

        if (pickup.Status != PickupStatus.Assigned)
            return ServiceResult.Fail("This task is no longer active.");

        pickup.Status = PickupStatus.Pending;
        pickup.DriverId = null;          // السائق صار فاضي
        pickup.ReturnReason = reason;    // آخر سبب بس
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    // المهمات اللي خلّصها: جمع Completed + توصيل Delivered (الأحدث أول)
    public async Task<IReadOnlyList<DriverHistoryItemModel>> GetDriverHistoryAsync(int driverUserId, int take = 20)
    {
        var pickups = await _uow.PickupRequests.FindAsync(p =>
            p.DriverId == driverUserId && p.Status == PickupStatus.Completed);

        var orders = await _uow.RewardOrders.FindAsync(o =>
            o.DriverId == driverUserId && o.Status == RewardOrderStatus.Delivered);

        var branchNames = (await _uow.Branches.GetAllAsync()).ToDictionary(b => b.Id, b => b.Name);
        var materialNames = (await _uow.MaterialTypes.GetAllAsync()).ToDictionary(m => m.Id, m => m.Name);

        var binIds = pickups.Select(p => p.BinId).Distinct().ToList();
        var bins = (await _uow.Bins.FindAsync(b => binIds.Contains(b.Id))).ToDictionary(b => b.Id);

        var productIds = orders.Select(o => o.ProductId).Distinct().ToList();
        var productNames = (await _uow.FactoryProducts.FindAsync(p => productIds.Contains(p.Id)))
            .ToDictionary(p => p.Id, p => p.Name);

        var pickupItems = pickups.Select(p =>
        {
            var bin = bins.GetValueOrDefault(p.BinId);
            return new DriverHistoryItemModel
            {
                Date = p.CompletedDate ?? p.CreatedAt,
                IsDelivery = false,
                Title = bin is null ? "—" : materialNames.GetValueOrDefault(bin.MaterialTypeId) ?? "—",
                BranchName = bin is null ? "—" : branchNames.GetValueOrDefault(bin.BranchId) ?? "—",
                Points = p.PointsEarned
            };
        });

        var deliveryItems = orders.Select(o => new DriverHistoryItemModel
        {
            Date = o.DeliveredDate ?? o.CreatedAt,
            IsDelivery = true,
            Title = $"{productNames.GetValueOrDefault(o.ProductId) ?? "—"} × {o.Quantity}",
            BranchName = branchNames.GetValueOrDefault(o.BranchId) ?? "—"
        });

        return pickupItems
            .Concat(deliveryItems)
            .OrderByDescending(i => i.Date)
            .Take(take)
            .ToList();
    }

    // ───────────────────────── 6D: مسؤول الفرع + الأدمن ─────────────────────────

    // طلبات فرعه بس (الطلب ما فيه BranchId، فبنوصله عن طريق حاويات الفرع)
    public async Task<IReadOnlyList<PickupListItemModel>> GetBranchPickupsAsync(
        int branchAdminUserId, PickupStatus? status)
    {
        var branchId = await GetBranchIdOfAsync(branchAdminUserId);
        if (branchId is null)
            return new List<PickupListItemModel>();

        var binIds = (await _uow.Bins.FindAsync(b => b.BranchId == branchId))
            .Select(b => b.Id)
            .ToList();

        var pickups = status is null
            ? await _uow.PickupRequests.FindAsync(p => binIds.Contains(p.BinId))
            : await _uow.PickupRequests.FindAsync(p => binIds.Contains(p.BinId) && p.Status == status);

        return await MapToPickupListAsync(pickups);
    }

    // الأدمن: كل الطلبات (عرض بس)
    public async Task<IReadOnlyList<PickupListItemModel>> GetAllPickupsAsync(PickupStatus? status)
    {
        var pickups = status is null
            ? await _uow.PickupRequests.GetAllAsync()
            : await _uow.PickupRequests.FindAsync(p => p.Status == status);

        return await MapToPickupListAsync(pickups);
    }

    
    public async Task<ServiceResult> CancelAsync(int branchAdminUserId, int pickupId)
    {
        var branchId = await GetBranchIdOfAsync(branchAdminUserId);
        if (branchId is null)
            return ServiceResult.Fail("Your account isn't linked to a branch.");

        var pickup = await _uow.PickupRequests.GetByIdAsync(pickupId);
        if (pickup is null)
            return ServiceResult.Fail("Pickup request not found.");

        var bin = await _uow.Bins.GetByIdAsync(pickup.BinId);

        // طلب فرع تاني = مش موجود بالنسبة إله
        if (bin is null || bin.BranchId != branchId)
            return ServiceResult.Fail("Pickup request not found.");

        if (pickup.Status != PickupStatus.Pending)
            return ServiceResult.Fail("Only pending requests can be cancelled.");



        pickup.Status = PickupStatus.Cancelled;   
        bin.Status = BinStatus.Available;
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    // ───────────────────────── Helpers ─────────────────────────

    private async Task<(ReportBinState State, Bin? Bin, MaterialType? Material)> CheckBinForReportAsync(
        int employeeId, string code)
    {
        if (string.IsNullOrWhiteSpace(code))
            return (ReportBinState.NotAvailable, null, null);

        var employee = await _userManager.FindByIdAsync(employeeId.ToString());
        if (employee?.BranchId is not int branchId
            || !await _userManager.IsInRoleAsync(employee, AppRoles.BranchEmployee))
            return (ReportBinState.NotAvailable, null, null);

        var bin = (await _uow.Bins.FindAsync(b => b.QRCode == code)).FirstOrDefault();

        // كود غلط أو حاوية فرع تاني: نفس الجواب، ما بنكشف إشي
        if (bin is null || bin.BranchId != branchId)
            return (ReportBinState.NotAvailable, null, null);

        var material = await _uow.MaterialTypes.GetByIdAsync(bin.MaterialTypeId);

        if (bin.Status == BinStatus.OutOfService)
            return (ReportBinState.OutOfService, bin, material);

        if (bin.Status == BinStatus.PickupRequested)
            return (ReportBinState.AlreadyReported, bin, material);

        // المادة لازم تكون جاهزة (إلها مصنع ونقاط)، وإلا الطلب ما بيعرف لوين يروح
        if (material is null || material.FactoryId is null || material.PointsPerPickup < 1)
            return (ReportBinState.NotAvailable, bin, material);

        return (ReportBinState.CanReport, bin, material);
    }

    // رقم الفرع لحساب BranchAdmin (من الداتابيس)، أو null
    private async Task<int?> GetBranchIdOfAsync(int userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user?.BranchId is not int branchId)
            return null;

        return await _userManager.IsInRoleAsync(user, AppRoles.BranchAdmin) ? branchId : null;
    }

    // طلبات ← سطور جدول مسؤول الفرع / الأدمن (كل الأسماء بدفعة وحدة، بدون N+1)
    private async Task<IReadOnlyList<PickupListItemModel>> MapToPickupListAsync(IReadOnlyList<PickupRequest> pickups)
    {
        if (pickups.Count == 0)
            return new List<PickupListItemModel>();

        var binIds = pickups.Select(p => p.BinId).Distinct().ToList();
        var bins = (await _uow.Bins.FindAsync(b => binIds.Contains(b.Id))).ToDictionary(b => b.Id);
        var branchNames = (await _uow.Branches.GetAllAsync()).ToDictionary(b => b.Id, b => b.Name);
        var materialNames = (await _uow.MaterialTypes.GetAllAsync()).ToDictionary(m => m.Id, m => m.Name);
        var factoryNames = (await _uow.Factories.GetAllAsync()).ToDictionary(f => f.Id, f => f.Name);

        var driverIds = pickups.Where(p => p.DriverId != null).Select(p => p.DriverId!.Value).Distinct().ToList();
        var driverNames = await _userManager.Users
            .Where(u => driverIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName);

        return pickups
            .Select(p =>
            {
                var bin = bins.GetValueOrDefault(p.BinId);
                return new PickupListItemModel
                {
                    Id = p.Id,
                    ReportedAt = p.CreatedAt,
                    BranchName = bin is null ? "—" : branchNames.GetValueOrDefault(bin.BranchId) ?? "—",
                    MaterialName = bin is null ? "—" : materialNames.GetValueOrDefault(bin.MaterialTypeId) ?? "—",
                    LocationDescription = bin?.LocationDescription ?? "—",
                    FactoryName = p.FactoryId is int fid ? factoryNames.GetValueOrDefault(fid) ?? "—" : "—",
                    DriverName = p.DriverId is int did ? driverNames.GetValueOrDefault(did) : null,
                    Status = p.Status,
                    PointsEarned = p.PointsEarned,
                    CompletedDate = p.CompletedDate
                };
            })
            .OrderBy(p => p.Status == PickupStatus.Pending ? 0 : p.Status == PickupStatus.Assigned ? 1 : 2)
            .ThenByDescending(p => p.ReportedAt)
            .ToList();
    }

    // رقم المصنع لحساب Factory (من الداتابيس)، أو null
    private async Task<int?> GetFactoryIdOfAsync(int userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user?.FactoryId is not int factoryId)
            return null;

        return await _userManager.IsInRoleAsync(user, AppRoles.Factory) ? factoryId : null;
    }

    // السائق بينفع ينعيّن إذا: تابع للمصنع + حسابه مش مقفول + المصنع مشغّله + مش مشغول
    private async Task<List<ApplicationUser>> GetEligibleDriversAsync(int factoryId)
    {
        var factoryDrivers = (await _userManager.GetUsersInRoleAsync(AppRoles.Driver))
            .Where(u => u.FactoryId == factoryId)
            .Where(u => u.LockoutEnd is null || u.LockoutEnd <= DateTimeOffset.UtcNow)
            .ToList();

        var ids = factoryDrivers.Select(u => u.Id).ToList();

        var onDutyIds = (await _uow.Drivers.FindAsync(d => ids.Contains(d.UserId) && d.IsAvailable))
            .Select(d => d.UserId)
            .ToHashSet();

        var busyIds = (await _uow.PickupRequests.FindAsync(p =>
                p.Status == PickupStatus.Assigned && p.DriverId != null && ids.Contains(p.DriverId.Value)))
            .Select(p => p.DriverId!.Value)
            .ToHashSet();

        var deliveringIds = (await _uow.RewardOrders.FindAsync(o =>
                o.Status == RewardOrderStatus.OutForDelivery && o.DriverId != null && ids.Contains(o.DriverId.Value)))
            .Select(o => o.DriverId!.Value);

        busyIds.UnionWith(deliveringIds);

        return factoryDrivers
            .Where(u => onDutyIds.Contains(u.Id) && !busyIds.Contains(u.Id))
            .ToList();
    }

    // طلبات ← سطور جدول (بنجيب الحاويات والفروع والمواد والسواقين مرة وحدة)
    private async Task<IReadOnlyList<FactoryPickupListItemModel>> MapToListAsync(IReadOnlyList<PickupRequest> pickups)
    {
        if (pickups.Count == 0)
            return new List<FactoryPickupListItemModel>();

        var binIds = pickups.Select(p => p.BinId).Distinct().ToList();
        var bins = (await _uow.Bins.FindAsync(b => binIds.Contains(b.Id))).ToDictionary(b => b.Id);
        var branchNames = (await _uow.Branches.GetAllAsync()).ToDictionary(b => b.Id, b => b.Name);
        var materialNames = (await _uow.MaterialTypes.GetAllAsync()).ToDictionary(m => m.Id, m => m.Name);

        var driverIds = pickups.Where(p => p.DriverId != null).Select(p => p.DriverId!.Value).Distinct().ToList();
        var driverNames = await _userManager.Users
            .Where(u => driverIds.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.FullName);

        return pickups
            .Select(p =>
            {
                var bin = bins.GetValueOrDefault(p.BinId);
                return new FactoryPickupListItemModel
                {
                    Id = p.Id,
                    ReportedAt = p.CreatedAt,
                    BranchName = bin is null ? "—" : branchNames.GetValueOrDefault(bin.BranchId) ?? "—",
                    MaterialName = bin is null ? "—" : materialNames.GetValueOrDefault(bin.MaterialTypeId) ?? "—",
                    LocationDescription = bin?.LocationDescription ?? "—",
                    Status = p.Status,
                    DriverName = p.DriverId is int did ? driverNames.GetValueOrDefault(did) : null,
                    ReturnReason = p.Status == PickupStatus.Pending ? p.ReturnReason : null
                };
            })
            .OrderBy(p => p.Status == PickupStatus.Pending ? 0 : p.Status == PickupStatus.Assigned ? 1 : 2)
            .ThenByDescending(p => p.ReportedAt)
            .ToList();
    }
}