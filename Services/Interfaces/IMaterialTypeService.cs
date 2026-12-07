using EcoLink.ViewModels.MaterialTypes;

namespace EcoLink.Services.Interfaces;

public interface IMaterialTypeService
{
    Task<IReadOnlyList<MaterialTypeListItemModel>> GetAllAsync();

    Task<MaterialTypeFormModel?> GetForEditAsync(int id);

    Task<ServiceResult> CreateAsync(MaterialTypeFormModel model);

    Task<ServiceResult> UpdateAsync(int id, MaterialTypeFormModel model);

    Task<ServiceResult> ToggleActiveAsync(int id);
}