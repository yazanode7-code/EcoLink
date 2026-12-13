using EcoLink.ViewModels.Common;
using EcoLink.ViewModels.MaterialTypes;

namespace EcoLink.Services.Interfaces;

public interface IMaterialTypeService
{
    Task<IReadOnlyList<MaterialTypeListItemModel>> GetAllAsync();

    Task<MaterialTypeFormModel?> GetForEditAsync(int id);

    Task<ServiceResult> UpdateAsync(int id, int factoryId, int pointsPerPickup);

    // المواد الجاهزة للحاويات: إلها مصنع ونقاط
    Task<IReadOnlyList<LookupItemModel>> GetReadyLookupAsync();
}
