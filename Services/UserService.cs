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
    // الـ roles اللي الأدمن بيقدر يعملها
    public static readonly string[] AdminCreatableRoles =
    {
        AppRoles.BranchAdmin,
        AppRoles.Factory,
        AppRoles.Driver
    };

    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IUnitOfWork _uow;

    public UserService(UserManager<ApplicationUser> userManager, IUnitOfWork uow)
    {
        _userManager = userManager;
        _uow = uow;
    }

    // ───────────────────────── Read ─────────────────────────

    public async Task<IReadOnlyList<UserListItemModel>> GetAllAsync()
    {
        var users = await _userManager.Users.AsNoTracking().ToListAsync();
        var branches = await _uow.Branches.GetAllAsync();
        var factories = await _uow.Factories.GetAllAsync();

        // role لكل مستخدم: استعلام لكل role (5) بدل استعلام لكل مستخدم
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
                IsActive = u.LockoutEnd is null || u.LockoutEnd <= DateTimeOffset.UtcNow
            })
            .ToList();
    }

    // ───────────────────────── Write ─────────────────────────

    public async Task<ServiceResult> CreateAsync(UserCreateModel model)
    {
        // 1) الـ Role مسموح؟
        if (!AdminCreatableRoles.Contains(model.Role))
            return ServiceResult.Fail("Invalid role.");

        // 2) الإيميل مستخدم؟
        var email = model.Email.Trim();
        if (await _userManager.FindByEmailAsync(email) is not null)
            return ServiceResult.Fail("This email is already used by another account.");

        var roleCheck = await ValidateRoleFieldsAsync(
            model.Role, model.BranchId, model.FactoryId, model.LicenseNumber, model.VehiclePlate);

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

        // 5) Transaction: يا الكل يا ولا إشي
        await using var transaction = await _uow.BeginTransactionAsync();

        var createResult = await _userManager.CreateAsync(user, model.Password);
        if (!createResult.Succeeded)
            return ServiceResult.Fail(string.Join(" ", createResult.Errors.Select(e => e.Description)));

        var roleResult = await _userManager.AddToRoleAsync(user, model.Role);
        if (!roleResult.Succeeded)
            return ServiceResult.Fail(string.Join(" ", roleResult.Errors.Select(e => e.Description)));

        if (model.Role == AppRoles.Driver)
        {
            await _uow.Drivers.AddAsync(new Driver
            {
                UserId = user.Id,
                LicenseNumber = model.LicenseNumber!.Trim(),
                VehiclePlate = model.VehiclePlate!.Trim(),
                IsAvailable = true
            });
            await _uow.CompleteAsync();
        }

        await transaction.CommitAsync();
        return ServiceResult.Success();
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
            return ServiceResult.Fail(string.Join(" ", updateResult.Errors.Select(e => e.Description)));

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

            await _uow.CompleteAsync();
        }

        await transaction.CommitAsync();
        return ServiceResult.Success();
    }


    // ───────────────────────── Helpers ─────────────────────────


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

}