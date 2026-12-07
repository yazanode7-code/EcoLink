using EcoLink.Models;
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
            .OrderByDescending(t => t.IsActive)
            .ThenBy(t => t.Name)
            .Select(t => new MaterialTypeListItemModel
            {
                Id = t.Id,
                Name = t.Name,
                IsActive = t.IsActive,
                BinsCount = binsPerType.GetValueOrDefault(t.Id),
                FactoryName = t.FactoryId is int fid                
                    ? factoryNames.GetValueOrDefault(fid)
                    : null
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

    public async Task<ServiceResult> CreateAsync(MaterialTypeFormModel model)
    {
        var name = model.Name.Trim();

        if (await _uow.MaterialTypes.AnyAsync(t => t.Name == name))
            return ServiceResult.Fail("A material type with this name already exists.");

        if (!await _uow.Factories.AnyAsync(f => f.Id == model.FactoryId))
            return ServiceResult.Fail("The selected factory does not exist.");

        var type = new MaterialType
        {
            Name = name,
            IsActive = true,
            FactoryId = model.FactoryId 
           
        };

        await _uow.MaterialTypes.AddAsync(type);
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAsync(int id, MaterialTypeFormModel model)
    {
        var type = await _uow.MaterialTypes.GetByIdAsync(id);
        if (type is null)
            return ServiceResult.Fail("Material type not found.");
        if (!await _uow.Factories.AnyAsync(f => f.Id == model.FactoryId))
            return ServiceResult.Fail("The selected factory does not exist.");
        var name = model.Name.Trim();

        if (await _uow.MaterialTypes.AnyAsync(t => t.Name == name && t.Id != id))
            return ServiceResult.Fail("Another material type already uses this name.");

        type.Name = name;
        type.FactoryId=model.FactoryId;  

        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> ToggleActiveAsync(int id)
    {
        var type = await _uow.MaterialTypes.GetByIdAsync(id);
        if (type is null)
            return ServiceResult.Fail("Material type not found.");

        type.IsActive = !type.IsActive;

        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }
}