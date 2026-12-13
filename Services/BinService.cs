using EcoLink.Constants;
using EcoLink.Models;
using EcoLink.Models.Enums;
using EcoLink.Repositories.Interfaces;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Bins;
using Microsoft.AspNetCore.Identity;

namespace EcoLink.Services;

// القواعد (مؤكدة من يزن):
// - Admin بيدير كل الحاويات، و BranchAdmin بيدير حاويات فرعه بس (full control)
// - الحاوية ما بتنتقل: الفرع ثابت بعد الإنشاء
// - كل الحاويات نفس الحجم (BinSettings بالـ appsettings)، فالحاوية ما إلها حقل حجم
// - المادة والمكان بيتعدّلوا
// - النقاط مش بالحاوية: بتيجي من المادة (الأدمن بيحددها)
// - ما في حذف: Out of Service وبترجع بكبسة
public class BinService : IBinService
{
    private readonly IUnitOfWork _uow;
    private readonly UserManager<ApplicationUser> _userManager;

    public BinService(IUnitOfWork uow, UserManager<ApplicationUser> userManager)
    {
        _uow = uow;
        _userManager = userManager;
    }

    // ───────────────────────── Read ─────────────────────────

    public async Task<IReadOnlyList<BinListItemModel>> GetAllAsync(int currentUserId)
    {
        var scope = await GetScopeAsync(currentUserId);
        if (!scope.CanAccessBins)
            return new List<BinListItemModel>();

        var bins = scope.IsAdmin
            ? await _uow.Bins.GetAllAsync()
            : await _uow.Bins.FindAsync(b => b.BranchId == scope.BranchId);

        var branches = await _uow.Branches.GetAllAsync();
        var materials = await _uow.MaterialTypes.GetAllAsync();

        var branchNames = branches.ToDictionary(b => b.Id, b => b.Name);
        var materialById = materials.ToDictionary(m => m.Id);

        return bins
            .Select(b => new BinListItemModel
            {
                Id = b.Id,
                BranchName = branchNames.GetValueOrDefault(b.BranchId) ?? "—",
                MaterialName = materialById.GetValueOrDefault(b.MaterialTypeId)?.Name ?? "—",
                PointsPerPickup = materialById.GetValueOrDefault(b.MaterialTypeId)?.PointsPerPickup ?? 0,
                LocationDescription = b.LocationDescription,
                Status = b.Status
            })
            .OrderBy(b => b.Status == BinStatus.OutOfService)   // المعطّلة آخر إشي
            .ThenBy(b => b.BranchName)
            .ThenBy(b => b.MaterialName)
            .ThenBy(b => b.LocationDescription)
            .ToList();
    }

    public async Task<BinEditModel?> GetForEditAsync(int currentUserId, int id)
    {
        var bin = await GetAccessibleBinAsync(currentUserId, id);
        if (bin is null)
            return null;

        var branch = await _uow.Branches.GetByIdAsync(bin.BranchId);

        return new BinEditModel
        {
            BranchName = branch?.Name ?? "—",
            MaterialTypeId = bin.MaterialTypeId,
            LocationDescription = bin.LocationDescription
        };
    }

    public async Task<BinQrModel?> GetQrAsync(int currentUserId, int id)
    {
        var bin = await GetAccessibleBinAsync(currentUserId, id);
        if (bin is null)
            return null;

        var branch = await _uow.Branches.GetByIdAsync(bin.BranchId);
        var material = await _uow.MaterialTypes.GetByIdAsync(bin.MaterialTypeId);

        return new BinQrModel
        {
            Id = bin.Id,
            BranchName = branch?.Name ?? "—",
            MaterialName = material?.Name ?? "—",
            LocationDescription = bin.LocationDescription,
            QRCode = bin.QRCode
        };
    }

    // ───────────────────────── Write ─────────────────────────

    public async Task<ServiceResult> CreateAsync(int currentUserId, BinFormModel model)
    {
        var scope = await GetScopeAsync(currentUserId);
        if (!scope.CanAccessBins)
            return ServiceResult.Fail("Your account isn't linked to a branch.");

        // الأدمن بيختار الفرع، ومسؤول الفرع فرعه هو (مش من الفورم)
        var branchId = scope.IsAdmin ? model.BranchId : scope.BranchId;

        if (branchId is null)
            return ServiceResult.Fail("Please select a branch.");
        if (!await _uow.Branches.AnyAsync(b => b.Id == branchId))
            return ServiceResult.Fail("The selected branch does not exist.");

        var materialCheck = await ValidateMaterialAsync(model.MaterialTypeId!.Value);
        if (!materialCheck.Succeeded)
            return materialCheck;

        var bin = new Bin
        {
            BranchId = branchId.Value,
            MaterialTypeId = model.MaterialTypeId!.Value,
            LocationDescription = model.LocationDescription.Trim(),
            QRCode = NewQrCode(),
            Status = BinStatus.Available
        };

        await _uow.Bins.AddAsync(bin);
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAsync(int currentUserId, int id, BinEditModel model)
    {
        var bin = await GetAccessibleBinAsync(currentUserId, id);
        if (bin is null)
            return ServiceResult.Fail("Bin not found.");

        var materialCheck = await ValidateMaterialAsync(model.MaterialTypeId!.Value);
        if (!materialCheck.Succeeded)
            return materialCheck;

        // بس المادة والمكان. الفرع ما بنلمسه
        bin.MaterialTypeId = model.MaterialTypeId!.Value;
        bin.LocationDescription = model.LocationDescription.Trim();

        await _uow.CompleteAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> ToggleServiceAsync(int currentUserId, int id)
    {
        var bin = await GetAccessibleBinAsync(currentUserId, id);
        if (bin is null)
            return ServiceResult.Fail("Bin not found.");

        if (bin.Status == BinStatus.OutOfService)
        {
            bin.Status = BinStatus.Available;
        }
        else
        {
            // سبب تقني: الحالة خانة وحدة. لو كتبنا OutOfService فوق PickupRequested
            // النظام بينسى إنه في طلب جمع شغّال
            if (bin.Status == BinStatus.PickupRequested)
                return ServiceResult.Fail("This bin has a pickup in progress. Wait until it is collected.");

            bin.Status = BinStatus.OutOfService;
        }

        await _uow.CompleteAsync();
        return ServiceResult.Success();
    }

    public async Task<ServiceResult> RegenerateQrAsync(int currentUserId, int id)
    {
        var bin = await GetAccessibleBinAsync(currentUserId, id);
        if (bin is null)
            return ServiceResult.Fail("Bin not found.");

        bin.QRCode = NewQrCode();   // الكود القديم بيبطل يشتغل
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    // ───────────────────────── Helpers ─────────────────────────

    // مين المستخدم وشو بيقدر يشوف
    private async Task<(bool IsAdmin, int? BranchId, bool CanAccessBins)> GetScopeAsync(int userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user is null)
            return (false, null, false);

        if (await _userManager.IsInRoleAsync(user, AppRoles.Admin))
            return (true, null, true);

        if (await _userManager.IsInRoleAsync(user, AppRoles.BranchAdmin) && user.BranchId is not null)
            return (false, user.BranchId, true);

        return (false, null, false);
    }

    // بيرجّع الحاوية (tracked) بس إذا المستخدم مسموحله يلمسها، وإلا null
    private async Task<Bin?> GetAccessibleBinAsync(int userId, int binId)
    {
        var scope = await GetScopeAsync(userId);
        if (!scope.CanAccessBins)
            return null;

        var bin = await _uow.Bins.GetByIdAsync(binId);
        if (bin is null)
            return null;

        if (!scope.IsAdmin && bin.BranchId != scope.BranchId)
            return null;   // حاوية فرع تاني: كأنها مش موجودة

        return bin;
    }

    private async Task<ServiceResult> ValidateMaterialAsync(int materialTypeId)
    {
        var material = await _uow.MaterialTypes.GetByIdAsync(materialTypeId);
        if (material is null)
            return ServiceResult.Fail("The selected material type does not exist.");

        if (material.FactoryId is null || material.PointsPerPickup < 1)
            return ServiceResult.Fail($"{material.Name} isn't ready yet (it needs a factory and points). Ask the system admin.");

        return ServiceResult.Success();
    }

    // 32 حرف عشوائي، مستحيل ينخمّن
    private static string NewQrCode() => Guid.NewGuid().ToString("N");
}
