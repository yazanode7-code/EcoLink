using EcoLink.ViewModels.MaterialTypes;

namespace EcoLink.Services.Interfaces;

public interface IMaterialTypeService
{
    Task<IReadOnlyList<MaterialTypeListItemModel>> GetAllAsync();

    Task<MaterialTypeFormModel?> GetForEditAsync(int id);

    Task<ServiceResult> AssignFactoryAsync(int id, int factoryId);
}