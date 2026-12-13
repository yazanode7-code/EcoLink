using EcoLink.Repositories.Interfaces;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Common;
using EcoLink.ViewModels.MaterialTypes;

namespace EcoLink.Services;

// المواد ثابتة (من الـ Seeder). الأدمن بيحدد لكل مادة: المصنع اللي بياخدها،
// والنقاط اللي بياخدها الفرع كل ما تنجمع حاوية منها
public class MaterialTypeService : IMaterialTypeService
{
    private readonly IUnitOfWork _uow;

    public MaterialTypeService(IUnitOfWork uow)
    {
        _uow = uow;
    }

    // ───────────────────────── Read ─────────────────────────

    public async Task<IReadOnlyList<MaterialTypeListItemModel>> GetAllAsync()
    {
        var types = await _uow.MaterialTypes.GetAllAsync();
        var bins = await _uow.Bins.GetAllAsync();
        var factories = await _uow.Factories.GetAllAsync();

        var binsPerType = bins
            .GroupBy(b => b.MaterialTypeId)
            .ToDictionary(g => g.Key, g => g.Count());

        var factoryNames = factories
            .ToDictionary(f => f.Id, f => f.Name);

        return types
            .OrderBy(t => t.Name)
            .Select(t => new MaterialTypeListItemModel
            {
                Id = t.Id,
                Name = t.Name,
                FactoryName = t.FactoryId is int fid
                    ? factoryNames.GetValueOrDefault(fid)
                    : null,
                PointsPerPickup = t.PointsPerPickup,
                BinsCount = binsPerType.GetValueOrDefault(t.Id)
            })
            .ToList();
    }

    public async Task<MaterialTypeFormModel?> GetForEditAsync(int id)
    {
        var type = await _uow.MaterialTypes.GetByIdAsync(id);
        if (type is null)
            return null;

        return new MaterialTypeFormModel
        {
            Name = type.Name,
            FactoryId = type.FactoryId,
            PointsPerPickup = type.PointsPerPickup > 0 ? type.PointsPerPickup : null
        };
    }

    public async Task<IReadOnlyList<LookupItemModel>> GetReadyLookupAsync()
    {
        var types = await _uow.MaterialTypes.FindAsync(m => m.FactoryId != null && m.PointsPerPickup > 0);

        return types
            .OrderBy(t => t.Name)
            .Select(t => new LookupItemModel { Id = t.Id, Name = t.Name })
            .ToList();
    }

    // ───────────────────────── Write ─────────────────────────

    public async Task<ServiceResult> UpdateAsync(int id, int factoryId, int pointsPerPickup)
    {
        var type = await _uow.MaterialTypes.GetByIdAsync(id);
        if (type is null)
            return ServiceResult.Fail("Material type not found.");

        if (!await _uow.Factories.AnyAsync(f => f.Id == factoryId))
            return ServiceResult.Fail("The selected factory does not exist.");

        if (pointsPerPickup < 1)
            return ServiceResult.Fail("Points must be at least 1.");

        type.FactoryId = factoryId;
        type.PointsPerPickup = pointsPerPickup;
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }
}
