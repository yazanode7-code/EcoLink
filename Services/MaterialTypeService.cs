using EcoLink.Repositories.Interfaces;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.MaterialTypes;

namespace EcoLink.Services;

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
            FactoryId = type.FactoryId
        };
    }

    // ───────────────────────── Write ─────────────────────────

    public async Task<ServiceResult> AssignFactoryAsync(int id, int factoryId)
    {
        var type = await _uow.MaterialTypes.GetByIdAsync(id);
        if (type is null)
            return ServiceResult.Fail("Material type not found.");

        if (!await _uow.Factories.AnyAsync(f => f.Id == factoryId))
            return ServiceResult.Fail("The selected factory does not exist.");

        type.FactoryId = factoryId;
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }
}