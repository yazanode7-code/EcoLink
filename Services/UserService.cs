using EcoLink.Constants;
using EcoLink.Models;
using EcoLink.Repositories.Interfaces;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace EcoLink.Services;

public class UserService : IUserService
{
    // الـ roles اللي الأدمن بيقدر يعملها (السواقين صار المصنع يعملهم)
    public static readonly string[] AdminCreatableRoles =
    {
        AppRoles.BranchAdmin,
        AppRoles.Factory
    };

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUnitOfWork _uow;

    public UserService(UserManager<ApplicationUser> userManager, IUnitOfWork uow)
    {
        _userManager = userManager;
        _uow = uow;
    }

    // ───────────────────────── Admin: Read ─────────────────────────

    public async Task<IReadOnlyList<UserListItemModel>> GetAllAsync()
    {
        var users = await _userManager.Users.AsNoTracking().ToListAsync();
        var branches = await _uow.Branches.GetAllAsync();
        var factories = await _uow.Factories.GetAllAsync();

        // role لكل مستخدم: استعلام لكل role بدل استعلام لكل مستخدم
        var roleByUserId = new Dictionary<int, string>();
        foreach (var role in AppRoles.All)
        {
            var usersInRole = await _userManager.GetUsersInRoleAsync(role);
            foreach (var u in usersInRole)
                roleByUserId[u.Id] = role;
        }

        var branchNames = branches.ToDictionary(b => b.Id, b => b.Name);
        var factoryNames = factories.ToDictionary(f => f.Id, f => f.Name);

        return users
            .OrderBy(u => u.FullName)
            .Select(u => new UserListItemModel
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                Role = roleByUserId.GetValueOrDefault(u.Id) ?? "—",
                Workplace = u.BranchId is int bid ? branchNames.GetValueOrDefault(bid)
                          : u.FactoryId is int fid ? factoryNames.GetValueOrDefault(fid)
                          : null,
                IsActive = IsActive(u)
            })
            .ToList();
    }

    public async Task<UserEditModel?> GetForEditAsync(int id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return null;

        var role = (await _userManager.GetRolesAsync(user)).FirstOrDefault() ?? string.Empty;

        var model = new UserEditModel
        {
            Email = user.Email ?? string.Empty,
            Role = role,
            FullName = user.FullName,
            PhoneNumber = user.PhoneNumber,
            BranchId = user.BranchId,
            FactoryId = user.FactoryId
        };

        if (role == AppRoles.Driver)
        {
            var driver = (await _uow.Drivers.FindAsync(d => d.UserId == id)).FirstOrDefault();
            model.LicenseNumber = driver?.LicenseNumber;
            model.VehiclePlate = driver?.VehiclePlate;
        }

        return model;
    }

    // ───────────────────────── Admin: Write ─────────────────────────

    public async Task<ServiceResult> CreateAsync(UserCreateModel model)
    {
        // 1) الـ Role مسموح؟
        if (!AdminCreatableRoles.Contains(model.Role))
            return ServiceResult.Fail("Invalid role.");

        // 2) الإيميل مستخدم؟
        var email = model.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
            return ServiceResult.Fail("This email is already used by another account.");

        // 3) قواعد كل Role
        var roleCheck = await ValidateRoleFieldsAsync(
            model.Role, model.BranchId, model.FactoryId, model.LicenseNumber, model.VehiclePlate);
        if (!roleCheck.Succeeded)
            return roleCheck;

        // 4) جهّز المستخدم: بس الحقول اللي إلها علاقة بالـ Role
        var user = new ApplicationUser
        {
            FullName = model.FullName.Trim(),
            Email = email,
            UserName = email,
            PhoneNumber = model.PhoneNumber?.Trim(),
            EmailConfirmed = true,
            BranchId = model.Role == AppRoles.BranchAdmin ? model.BranchId : null,
            FactoryId = model.Role is AppRoles.Factory or AppRoles.Driver ? model.FactoryId : null
        };

        var driverProfile = model.Role == AppRoles.Driver
            ? new Driver
            {
                LicenseNumber = model.LicenseNumber!.Trim(),
                VehiclePlate = model.VehiclePlate!.Trim(),
                IsAvailable = true
            }
            : null;

        // 5) إنشاء بـ transaction
        return await CreateUserWithRoleAsync(user, model.Password, model.Role, driverProfile);
    }

    public async Task<ServiceResult> UpdateAsync(int id, UserEditModel model)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return ServiceResult.Fail("User not found.");

        // الـ Role من الداتابيس، مش من الفورم
        var role = (await _userManager.GetRolesAsync(user)).FirstOrDefault() ?? string.Empty;

        var roleCheck = await ValidateRoleFieldsAsync(
            role, model.BranchId, model.FactoryId, model.LicenseNumber, model.VehiclePlate,
            excludeUserId: id);
        if (!roleCheck.Succeeded)
            return roleCheck;

        await using var transaction = await _uow.BeginTransactionAsync();

        // 1) المستخدم
        user.FullName = model.FullName.Trim();
        user.PhoneNumber = model.PhoneNumber?.Trim();
        user.BranchId = role is AppRoles.BranchAdmin or AppRoles.BranchEmployee ? model.BranchId : null;
        user.FactoryId = role is AppRoles.Factory or AppRoles.Driver ? model.FactoryId : null;

        var updateResult = await _userManager.UpdateAsync(user);
        if (!updateResult.Succeeded)
            return ServiceResult.Fail(JoinErrors(updateResult));

        // 2) بيانات السائق
        if (role == AppRoles.Driver)
        {
            var driver = (await _uow.Drivers.FindAsync(d => d.UserId == id)).FirstOrDefault();

            if (driver is null)
            {
                await _uow.Drivers.AddAsync(new Driver
                {
                    UserId = id,
                    LicenseNumber = model.LicenseNumber!.Trim(),
                    VehiclePlate = model.VehiclePlate!.Trim(),
                    IsAvailable = true
                });
            }
            else
            {
                driver.LicenseNumber = model.LicenseNumber!.Trim();
                driver.VehiclePlate = model.VehiclePlate!.Trim();
                _uow.Drivers.Update(driver);
            }

            try
            {
                await _uow.CompleteAsync();
            }
            catch (DbUpdateException)
            {
                return ServiceResult.Fail("This license number or vehicle plate is already registered.");
            }
        }

        await transaction.CommitAsync();
        return ServiceResult.Success();
    }

    // ───────────────────────── Password ─────────────────────────

    public async Task<ResetPasswordModel?> GetForResetPasswordAsync(int id)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return null;

        return new ResetPasswordModel
        {
            FullName = user.FullName,
            Email = user.Email ?? string.Empty
        };
    }

    public async Task<ServiceResult> ResetPasswordAsync(int id, string newPassword)
    {
        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return ServiceResult.Fail("User not found.");

        var token = await _userManager.GeneratePasswordResetTokenAsync(user);
        var result = await _userManager.ResetPasswordAsync(user, token, newPassword);

        if (!result.Succeeded)
            return ServiceResult.Fail(JoinErrors(result));

        return ServiceResult.Success();
    }

    // ───────────────────────── Lock ─────────────────────────

    public async Task<ServiceResult> ToggleLockAsync(int id, int currentUserId)
    {
        if (id == currentUserId)
            return ServiceResult.Fail("You can't deactivate your own account.");

        var user = await _userManager.FindByIdAsync(id.ToString());
        if (user is null)
            return ServiceResult.Fail("User not found.");

        if (await _userManager.IsInRoleAsync(user, AppRoles.Admin))
            return ServiceResult.Fail("Admin accounts can't be deactivated.");

        IdentityResult result;
        if (!IsActive(user))
        {
            // تفعيل
            result = await _userManager.SetLockoutEndDateAsync(user, null);
            if (result.Succeeded)
                await _userManager.ResetAccessFailedCountAsync(user);
        }
        else
        {
            // تعطيل
            await _userManager.SetLockoutEnabledAsync(user, true);
            result = await _userManager.SetLockoutEndDateAsync(user, DateTimeOffset.MaxValue);
            if (result.Succeeded)
                await _userManager.UpdateSecurityStampAsync(user);
        }

        if (!result.Succeeded)
            return ServiceResult.Fail(JoinErrors(result));

        return ServiceResult.Success();
    }

    // ───────────────────────── Branch Admin ─────────────────────────

    public async Task<IReadOnlyList<UserListItemModel>> GetBranchEmployeesAsync(int branchAdminId)
    {
        var branchAdmin = await _userManager.FindByIdAsync(branchAdminId.ToString());
        if (branchAdmin?.BranchId is not int branchId)
            return new List<UserListItemModel>();

        var employees = await _userManager.GetUsersInRoleAsync(AppRoles.BranchEmployee);

        return employees
            .Where(u => u.BranchId == branchId)
            .OrderBy(u => u.FullName)
            .Select(u => new UserListItemModel
            {
                Id = u.Id,
                FullName = u.FullName,
                Email = u.Email ?? string.Empty,
                Role = AppRoles.BranchEmployee,
                IsActive = IsActive(u)
            })
            .ToList();
    }

    public async Task<ServiceResult> CreateBranchEmployeeAsync(int branchAdminId, BranchEmployeeCreateModel model)
    {
        var branchAdmin = await _userManager.FindByIdAsync(branchAdminId.ToString());
        if (branchAdmin?.BranchId is not int branchId)
            return ServiceResult.Fail("Your account isn't linked to a branch. Please contact the system admin.");

        var email = model.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
            return ServiceResult.Fail("This email is already used by another account.");

        var user = new ApplicationUser
        {
            FullName = model.FullName.Trim(),
            Email = email,
            UserName = email,
            PhoneNumber = model.PhoneNumber?.Trim(),
            EmailConfirmed = true,
            BranchId = branchId          // ← من المسؤول، مش من الفورم
        };

        return await CreateUserWithRoleAsync(user, model.Password, AppRoles.BranchEmployee);
    }

    // ───────────────────────── Factory ─────────────────────────

    public async Task<IReadOnlyList<FactoryDriverListItemModel>> GetFactoryDriversAsync(int factoryUserId)
    {
        var factoryUser = await _userManager.FindByIdAsync(factoryUserId.ToString());
        if (factoryUser?.FactoryId is not int factoryId)
            return new List<FactoryDriverListItemModel>();

        var drivers = (await _userManager.GetUsersInRoleAsync(AppRoles.Driver))
            .Where(u => u.FactoryId == factoryId)
            .ToList();

        var driverIds = drivers.Select(d => d.Id).ToList();
        var profiles = (await _uow.Drivers.FindAsync(d => driverIds.Contains(d.UserId)))
            .ToDictionary(p => p.UserId);

        return drivers
            .OrderBy(u => u.FullName)
            .Select(u => new FactoryDriverListItemModel
            {
                Id = u.Id,
                FullName = u.FullName,
                PhoneNumber = u.PhoneNumber,
                LicenseNumber = profiles.GetValueOrDefault(u.Id)?.LicenseNumber,
                VehiclePlate = profiles.GetValueOrDefault(u.Id)?.VehiclePlate,
                IsActive = IsActive(u),
                IsOnDuty = profiles.GetValueOrDefault(u.Id)?.IsAvailable ?? false,
            })
            .ToList();
    }

    public async Task<ServiceResult> CreateFactoryDriverAsync(int factoryUserId, FactoryDriverCreateModel model)
    {
        var factoryUser = await _userManager.FindByIdAsync(factoryUserId.ToString());
        if (factoryUser?.FactoryId is not int factoryId)
            return ServiceResult.Fail("Your account isn't linked to a factory. Please contact the system admin.");

        var email = model.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
            return ServiceResult.Fail("This email is already used by another account.");

        var roleCheck = await ValidateRoleFieldsAsync(
            AppRoles.Driver, null, factoryId, model.LicenseNumber, model.VehiclePlate);
        if (!roleCheck.Succeeded)
            return roleCheck;

        var user = new ApplicationUser
        {
            FullName = model.FullName.Trim(),
            Email = email,
            UserName = email,
            PhoneNumber = model.PhoneNumber?.Trim(),
            EmailConfirmed = true,
            FactoryId = factoryId          // ← من حساب المصنع، مش من الفورم
        };

        var driverProfile = new Driver
        {
            LicenseNumber = model.LicenseNumber.Trim(),
            VehiclePlate = model.VehiclePlate.Trim(),
            IsAvailable = true
        };

        return await CreateUserWithRoleAsync(user, model.Password, AppRoles.Driver, driverProfile);
    }



    public async Task<ServiceResult> ToggleDriverDutyAsync(int factoryUserId, int driverUserId)
    {
        var check = await CheckManagedUserAsync(factoryUserId, driverUserId);
        if (!check.Succeeded)
            return check;

        var profile = (await _uow.Drivers.FindAsync(d => d.UserId == driverUserId)).FirstOrDefault();
        if (profile is null)
            return ServiceResult.Fail("Driver profile not found.");

        profile.IsAvailable = !profile.IsAvailable;
        _uow.Drivers.Update(profile);
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }




    // ───────────────────────── Managed users ─────────────────────────
    // BranchAdmin ← موظفين فرعه  |  Factory ← سواقين مصنعه

    public async Task<ResetPasswordModel?> GetManagedUserForResetPasswordAsync(int managerId, int userId)
    {
        var check = await CheckManagedUserAsync(managerId, userId);
        if (!check.Succeeded)
            return null;

        return await GetForResetPasswordAsync(userId);
    }

    public async Task<ServiceResult> ResetManagedUserPasswordAsync(int managerId, int userId, string newPassword)
    {
        var check = await CheckManagedUserAsync(managerId, userId);
        if (!check.Succeeded)
            return check;

        return await ResetPasswordAsync(userId, newPassword);
    }

    public async Task<ServiceResult> ToggleManagedUserLockAsync(int managerId, int userId)
    {
        var check = await CheckManagedUserAsync(managerId, userId);
        if (!check.Succeeded)
            return check;

        return await ToggleLockAsync(userId, managerId);
    }

    // ───────────────────────── Helpers ─────────────────────────

    // بتعمل المستخدم + الـ role (+ سطر السائق إذا في) بـ transaction وحدة
    private async Task<ServiceResult> CreateUserWithRoleAsync(
        ApplicationUser user, string password, string role, Driver? driverProfile = null)
    {
        await using var transaction = await _uow.BeginTransactionAsync();

        var createResult = await _userManager.CreateAsync(user, password);
        if (!createResult.Succeeded)
            return ServiceResult.Fail(JoinErrors(createResult));

        var roleResult = await _userManager.AddToRoleAsync(user, role);
        if (!roleResult.Succeeded)
            return ServiceResult.Fail(JoinErrors(roleResult));

        if (driverProfile is not null)
        {
            driverProfile.UserId = user.Id;
            await _uow.Drivers.AddAsync(driverProfile);

            try
            {
                await _uow.CompleteAsync();
            }
            catch (DbUpdateException)
            {
                return ServiceResult.Fail("This license number or vehicle plate is already registered.");
            }
        }

        await transaction.CommitAsync();
        return ServiceResult.Success();
    }

    // هالمستخدم تحت إدارة هالمدير؟
    private async Task<ServiceResult> CheckManagedUserAsync(int managerId, int userId)
    {
        var manager = await _userManager.FindByIdAsync(managerId.ToString());
        var target = await _userManager.FindByIdAsync(userId.ToString());

        if (manager is null || target is null)
            return ServiceResult.Fail("User not found.");

        if (await _userManager.IsInRoleAsync(manager, AppRoles.BranchAdmin))
        {
            if (manager.BranchId is not null
                && target.BranchId == manager.BranchId
                && await _userManager.IsInRoleAsync(target, AppRoles.BranchEmployee))
                return ServiceResult.Success();
        }
        else if (await _userManager.IsInRoleAsync(manager, AppRoles.Factory))
        {
            if (manager.FactoryId is not null
                && target.FactoryId == manager.FactoryId
                && await _userManager.IsInRoleAsync(target, AppRoles.Driver))
                return ServiceResult.Success();
        }

        // ما بنكشف إذا المستخدم موجود عند غيرك
        return ServiceResult.Fail("User not found.");
    }

    private async Task<ServiceResult> ValidateRoleFieldsAsync(
        string role,
        int? branchId,
        int? factoryId,
        string? licenseNumber,
        string? vehiclePlate,
        int? excludeUserId = null)
    {
        switch (role)
        {
            case AppRoles.BranchAdmin:
            case AppRoles.BranchEmployee:
                if (branchId is null)
                    return ServiceResult.Fail("Please select a branch.");
                if (!await _uow.Branches.AnyAsync(b => b.Id == branchId))
                    return ServiceResult.Fail("The selected branch does not exist.");
                break;

            case AppRoles.Factory:
                if (factoryId is null)
                    return ServiceResult.Fail("Please select a factory.");
                if (!await _uow.Factories.AnyAsync(f => f.Id == factoryId))
                    return ServiceResult.Fail("The selected factory does not exist.");

                var factoryAccounts = await _userManager.GetUsersInRoleAsync(AppRoles.Factory);
                if (factoryAccounts.Any(u => u.FactoryId == factoryId && u.Id != excludeUserId))
                    return ServiceResult.Fail("This factory already has an account.");
                break;

            case AppRoles.Driver:
                if (factoryId is null)
                    return ServiceResult.Fail("Please select a factory.");
                if (!await _uow.Factories.AnyAsync(f => f.Id == factoryId))
                    return ServiceResult.Fail("The selected factory does not exist.");
                if (string.IsNullOrWhiteSpace(licenseNumber))
                    return ServiceResult.Fail("License number is required for drivers.");
                if (string.IsNullOrWhiteSpace(vehiclePlate))
                    return ServiceResult.Fail("Vehicle plate is required for drivers.");

                var license = licenseNumber.Trim();
                var plate = vehiclePlate.Trim();
                if (await _uow.Drivers.AnyAsync(d => d.LicenseNumber == license && d.UserId != excludeUserId))
                    return ServiceResult.Fail("This license number is already registered.");
                if (await _uow.Drivers.AnyAsync(d => d.VehiclePlate == plate && d.UserId != excludeUserId))
                    return ServiceResult.Fail("This vehicle plate is already registered.");
                break;
        }

        return ServiceResult.Success();
    }

    private static bool IsActive(ApplicationUser user)
        => user.LockoutEnd is null || user.LockoutEnd <= DateTimeOffset.UtcNow;

    private static string JoinErrors(IdentityResult result)
        => string.Join(" ", result.Errors.Select(e => e.Description));
}