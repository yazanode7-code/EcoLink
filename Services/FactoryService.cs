using EcoLink.Models;
using EcoLink.Repositories.Interfaces;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Factories;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using EcoLink.ViewModels.Common;   


namespace EcoLink.Services;

public class FactoryService : IFactoryService
{
    private readonly IUnitOfWork _uow;
    private readonly UserManager<ApplicationUser> _userManager;

    public FactoryService(IUnitOfWork uow, UserManager<ApplicationUser> userManager)
    {
        _uow = uow;
        _userManager = userManager;
    }

    // ───────────────────────── Read ─────────────────────────

    public async Task<IReadOnlyList<FactoryListItemModel>> GetAllAsync()
    {
        var factories = await _uow.Factories.GetAllAsync();
        var materialTypes = await _uow.MaterialTypes.FindAsync(m => m.FactoryId != null);

        var userFactoryIds = await _userManager.Users
            .Where(u => u.FactoryId != null)
            .Select(u => u.FactoryId!.Value)
            .ToListAsync();

        var materialsPerFactory = materialTypes
            .GroupBy(m => m.FactoryId!.Value)
            .ToDictionary(g => g.Key, g => g.Count());

        var usersPerFactory = userFactoryIds
            .GroupBy(id => id)
            .ToDictionary(g => g.Key, g => g.Count());

        return factories
            .OrderBy(f => f.Name)
            .Select(f => new FactoryListItemModel
            {
                Id = f.Id,
                Name = f.Name,
                PhoneNumber = f.PhoneNumber,
                Address = f.Address,
                MaterialTypesCount = materialsPerFactory.GetValueOrDefault(f.Id),
                UsersCount = usersPerFactory.GetValueOrDefault(f.Id)
            })
            .ToList();
    }

    public async Task<FactoryFormModel?> GetForEditAsync(int id)
    {
        var factory = await _uow.Factories.GetByIdAsync(id);
        if (factory is null)
            return null;

        return new FactoryFormModel
        {
            Name = factory.Name,
            Address = factory.Address,
            PhoneNumber = factory.PhoneNumber
        };
    }

    // ───────────────────────── Write ─────────────────────────

    public async Task<ServiceResult> CreateAsync(FactoryFormModel model)
    {
        var name = model.Name.Trim();

        if (await _uow.Factories.AnyAsync(f => f.Name == name))
            return ServiceResult.Fail("A factory with this name already exists.");

        var factory = new Factory
        {
            Name = name,
            Address = model.Address?.Trim(),
            PhoneNumber = model.PhoneNumber?.Trim()
        };

        await _uow.Factories.AddAsync(factory);
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAsync(int id, FactoryFormModel model)
    {
        var factory = await _uow.Factories.GetByIdAsync(id);
        if (factory is null)
            return ServiceResult.Fail("Factory not found.");

        var name = model.Name.Trim();

        if (await _uow.Factories.AnyAsync(f => f.Name == name && f.Id != id))
            return ServiceResult.Fail("Another factory already uses this name.");

        factory.Name = name;
        factory.Address = model.Address?.Trim();
        factory.PhoneNumber = model.PhoneNumber?.Trim();

        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> DeleteAsync(int id)
    {
        var factory = await _uow.Factories.GetByIdAsync(id);
        if (factory is null)
            return ServiceResult.Fail("Factory not found.");

        if (await _userManager.Users.AnyAsync(u => u.FactoryId == id))
            return ServiceResult.Fail("Cannot delete a factory that still has users (factory account or drivers).");

        if (await _uow.MaterialTypes.AnyAsync(m => m.FactoryId == id))
            return ServiceResult.Fail("Cannot delete a factory that still handles material types. Move them to another factory first.");

        if (await _uow.FactoryProducts.AnyAsync(p => p.FactoryId == id))
            return ServiceResult.Fail("Cannot delete a factory that has reward products.");

        if (await _uow.PickupRequests.AnyAsync(p => p.FactoryId == id))
            return ServiceResult.Fail("Cannot delete a factory that has pickup history.");

        _uow.Factories.Remove(factory);
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    public async Task<IReadOnlyList<LookupItemModel>> GetLookupAsync()
    {
        var factories = await _uow.Factories.GetAllAsync();

        return factories
            .OrderBy(f => f.Name)
            .Select(f => new LookupItemModel { Id = f.Id, Name = f.Name })
            .ToList();
    }

}