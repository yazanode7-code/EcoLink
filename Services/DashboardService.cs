using EcoLink.Constants;
using EcoLink.Models;
using EcoLink.Models.Enums;
using EcoLink.Repositories.Interfaces;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Dashboard;
using Microsoft.AspNetCore.Identity;

namespace EcoLink.Services;

// الداشبورد: أرقام بس، كل دور بيشوف نطاقه (الفرع / المصنع من الداتابيس)
public class DashboardService : IDashboardService
{
    private const int TopBranchesCount = 5;

    private readonly IUnitOfWork _uow;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IPickupService _pickupService;

    public DashboardService(IUnitOfWork uow, UserManager<ApplicationUser> userManager, IPickupService pickupService)
    {
        _uow = uow;
        _userManager = userManager;
        _pickupService = pickupService;   // عدد السواقين الفاضيين (نفس الشروط)
    }

    // ───────────────────────── الأدمن ─────────────────────────

    public async Task<AdminDashboardModel> GetAdminAsync()
    {
        var branches = await _uow.Branches.GetAllAsync();
        var wallets = await _uow.Wallets.GetAllAsync();

        // عدد الطلبات المكتملة لكل فرع (الطلب ← الحاوية ← الفرع)
        var completed = await _uow.PickupRequests.FindAsync(p => p.Status == PickupStatus.Completed);
        var binBranch = (await _uow.Bins.GetAllAsync()).ToDictionary(b => b.Id, b => b.BranchId);
        var completedPerBranch = completed
            .Where(p => binBranch.ContainsKey(p.BinId))
            .GroupBy(p => binBranch[p.BinId])
            .ToDictionary(g => g.Key, g => g.Count());

        var balances = wallets.ToDictionary(w => w.BranchId, w => w.Balance);

        return new AdminDashboardModel
        {
            BranchesCount = branches.Count,
            BinsCount = binBranch.Count,
            FactoriesCount = await _uow.Factories.CountAsync(),
            PendingPickups = await _uow.PickupRequests.CountAsync(p => p.Status == PickupStatus.Pending),
            PendingRewardOrders = await _uow.RewardOrders.CountAsync(o => o.Status == RewardOrderStatus.Pending),
            TotalPoints = wallets.Sum(w => w.Balance),
            TopBranches = branches
                .Select(b => new TopBranchModel
                {
                    Id = b.Id,
                    Name = b.Name,
                    Balance = balances.GetValueOrDefault(b.Id),
                    CompletedPickups = completedPerBranch.GetValueOrDefault(b.Id)
                })
                .OrderByDescending(b => b.Balance)
                .ThenByDescending(b => b.CompletedPickups)
                .Take(TopBranchesCount)
                .ToList()
        };
    }

    // ───────────────────────── مسؤول الفرع ─────────────────────────

    public async Task<BranchAdminDashboardModel?> GetBranchAdminAsync(int branchAdminUserId)
    {
        var user = await _userManager.FindByIdAsync(branchAdminUserId.ToString());
        if (user?.BranchId is not int branchId || !await _userManager.IsInRoleAsync(user, AppRoles.BranchAdmin))
            return null;

        var branch = await _uow.Branches.GetByIdAsync(branchId);
        var wallet = (await _uow.Wallets.FindAsync(w => w.BranchId == branchId)).FirstOrDefault();

        var bins = await _uow.Bins.FindAsync(b => b.BranchId == branchId);
        var binIds = bins.Select(b => b.Id).ToList();

        return new BranchAdminDashboardModel
        {
            BranchName = branch?.Name ?? "—",
            Balance = wallet?.Balance ?? 0,
            OpenPickups = await _uow.PickupRequests.CountAsync(p => binIds.Contains(p.BinId)
                && (p.Status == PickupStatus.Pending || p.Status == PickupStatus.Assigned)),
            OpenRewardOrders = await _uow.RewardOrders.CountAsync(o => o.BranchId == branchId
                && (o.Status == RewardOrderStatus.Pending
                    || o.Status == RewardOrderStatus.Approved
                    || o.Status == RewardOrderStatus.OutForDelivery)),
            BinsAvailable = bins.Count(b => b.Status == BinStatus.Available),
            BinsReported = bins.Count(b => b.Status == BinStatus.PickupRequested),
            BinsOutOfService = bins.Count(b => b.Status == BinStatus.OutOfService)
        };
    }

    // ───────────────────────── الموظف ─────────────────────────

    public async Task<EmployeeDashboardModel> GetEmployeeAsync(int employeeUserId)
    {
        var user = await _userManager.FindByIdAsync(employeeUserId.ToString());
        var branch = user?.BranchId is int branchId ? await _uow.Branches.GetByIdAsync(branchId) : null;

        return new EmployeeDashboardModel { BranchName = branch?.Name ?? "—" };
    }

    // ───────────────────────── المصنع ─────────────────────────

    public async Task<FactoryDashboardModel?> GetFactoryAsync(int factoryUserId)
    {
        var user = await _userManager.FindByIdAsync(factoryUserId.ToString());
        if (user?.FactoryId is not int factoryId || !await _userManager.IsInRoleAsync(user, AppRoles.Factory))
            return null;

        var factory = await _uow.Factories.GetByIdAsync(factoryId);

        var products = await _uow.FactoryProducts.FindAsync(p => p.FactoryId == factoryId);
        var productIds = products.Select(p => p.Id).ToList();

        // السواقين: الكل ← On duty ← مشغولين (جمع Assigned أو توصيل OutForDelivery)
        var driverIds = (await _userManager.GetUsersInRoleAsync(AppRoles.Driver))
            .Where(u => u.FactoryId == factoryId)
            .Select(u => u.Id)
            .ToList();

        var onDuty = await _uow.Drivers.CountAsync(d => driverIds.Contains(d.UserId) && d.IsAvailable);

        var busy = (await _uow.PickupRequests.FindAsync(p => p.Status == PickupStatus.Assigned
                && p.DriverId != null && driverIds.Contains(p.DriverId.Value)))
            .Select(p => p.DriverId!.Value)
            .ToHashSet();

        busy.UnionWith((await _uow.RewardOrders.FindAsync(o => o.Status == RewardOrderStatus.OutForDelivery
                && o.DriverId != null && driverIds.Contains(o.DriverId.Value)))
            .Select(o => o.DriverId!.Value));

        return new FactoryDashboardModel
        {
            FactoryName = factory?.Name ?? "—",
            PendingPickups = await _uow.PickupRequests.CountAsync(p => p.FactoryId == factoryId
                && p.Status == PickupStatus.Pending),
            PendingRewardOrders = await _uow.RewardOrders.CountAsync(o => productIds.Contains(o.ProductId)
                && o.Status == RewardOrderStatus.Pending),
            ApprovedRewardOrders = await _uow.RewardOrders.CountAsync(o => productIds.Contains(o.ProductId)
                && o.Status == RewardOrderStatus.Approved),
            DriversTotal = driverIds.Count,
            DriversOnDuty = onDuty,
            DriversBusy = busy.Count,
            DriversFree = (await _pickupService.GetAvailableDriversAsync(factoryUserId)).Count,
            OutOfStockProducts = products.Count(p => p.IsActive && p.StockQuantity == 0)
        };
    }
}
