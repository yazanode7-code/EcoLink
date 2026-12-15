using EcoLink.ViewModels.Dashboard;

namespace EcoLink.Services.Interfaces;

// أرقام الصفحة الرئيسية لكل دور (قراءة بس)
public interface IDashboardService
{
    Task<AdminDashboardModel> GetAdminAsync();
    Task<BranchAdminDashboardModel?> GetBranchAdminAsync(int branchAdminUserId);
    Task<EmployeeDashboardModel> GetEmployeeAsync(int employeeUserId);
    Task<FactoryDashboardModel?> GetFactoryAsync(int factoryUserId);
}
