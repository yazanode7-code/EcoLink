using EcoLink.ViewModels.Users;

namespace EcoLink.Services.Interfaces;

public interface IUserService
{
    // ───── Admin ─────
    Task<IReadOnlyList<UserListItemModel>> GetAllAsync();
    Task<ServiceResult> CreateAsync(UserCreateModel model);
    Task<UserEditModel?> GetForEditAsync(int id);
    Task<ServiceResult> UpdateAsync(int id, UserEditModel model);

    // ───── Password / Lock (Admin) ─────
    Task<ResetPasswordModel?> GetForResetPasswordAsync(int id);
    Task<ServiceResult> ResetPasswordAsync(int id, string newPassword);
    Task<ServiceResult> ToggleLockAsync(int id, int currentUserId);

    // ───── Branch Admin ─────
    Task<IReadOnlyList<UserListItemModel>> GetBranchEmployeesAsync(int branchAdminId);
    Task<ServiceResult> CreateBranchEmployeeAsync(int branchAdminId, BranchEmployeeCreateModel model);

    // ───── Factory ─────
    Task<IReadOnlyList<FactoryDriverListItemModel>> GetFactoryDriversAsync(int factoryUserId);
    Task<ServiceResult> CreateFactoryDriverAsync(int factoryUserId, FactoryDriverCreateModel model);

    Task<ServiceResult> ToggleDriverDutyAsync(int factoryUserId, int driverUserId);

    // ───── Managed users (Branch Admin → employees, Factory → drivers) ─────
    Task<ResetPasswordModel?> GetManagedUserForResetPasswordAsync(int managerId, int userId);
    Task<ServiceResult> ResetManagedUserPasswordAsync(int managerId, int userId, string newPassword);
    Task<ServiceResult> ToggleManagedUserLockAsync(int managerId, int userId);
}