using EcoLink.Models.Enums;
using EcoLink.ViewModels.Common;
using EcoLink.ViewModels.Pickups;

namespace EcoLink.Services.Interfaces;

public interface IPickupService
{
    // ───── 6A: الموظف ─────
    Task<ReportBinModel> GetReportPageAsync(int employeeId, string code);
    Task<ServiceResult> ReportAsync(int employeeId, string code);

    // ───── 6B: المصنع ─────
    Task<IReadOnlyList<FactoryPickupListItemModel>> GetFactoryPickupsAsync(int factoryUserId, PickupStatus? status);
    Task<IReadOnlyList<LookupItemModel>> GetAvailableDriversAsync(int factoryUserId);
    Task<ServiceResult> AssignDriverAsync(int factoryUserId, int pickupId, int driverUserId);

    // ───── 6C: السائق ─────
    Task<DriverTaskModel?> GetDriverTaskAsync(int driverUserId);
    Task<ServiceResult> CollectAsync(int driverUserId, int pickupId);
    Task<ServiceResult> ReturnAsync(int driverUserId, int pickupId, string? reason);
    Task<IReadOnlyList<DriverHistoryItemModel>> GetDriverHistoryAsync(int driverUserId, int take = 20);

    // ───── 6D: مسؤول الفرع + الأدمن ─────
    Task<IReadOnlyList<PickupListItemModel>> GetBranchPickupsAsync(int branchAdminUserId, PickupStatus? status);
    Task<IReadOnlyList<PickupListItemModel>> GetAllPickupsAsync(PickupStatus? status);
    Task<ServiceResult> CancelAsync(int branchAdminUserId, int pickupId);
}