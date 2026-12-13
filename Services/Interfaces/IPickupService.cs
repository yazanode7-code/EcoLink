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
}
