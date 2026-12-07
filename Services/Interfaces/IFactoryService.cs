using EcoLink.ViewModels.Factories;
using EcoLink.ViewModels.Common;   


namespace EcoLink.Services.Interfaces;

public interface IFactoryService
{
    Task<IReadOnlyList<FactoryListItemModel>> GetAllAsync();

    Task<FactoryFormModel?> GetForEditAsync(int id);

    Task<ServiceResult> CreateAsync(FactoryFormModel model);

    Task<ServiceResult> UpdateAsync(int id, FactoryFormModel model);

    Task<ServiceResult> DeleteAsync(int id);
    Task<IReadOnlyList<LookupItemModel>> GetLookupAsync();
}