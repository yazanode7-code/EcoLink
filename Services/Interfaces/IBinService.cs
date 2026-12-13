using EcoLink.ViewModels.Bins;

namespace EcoLink.Services.Interfaces;

// كل ميثود بتاخد currentUserId:
// Admin ← كل الحاويات  |  BranchAdmin ← حاويات فرعه بس
public interface IBinService
{
    Task<IReadOnlyList<BinListItemModel>> GetAllAsync(int currentUserId);

    Task<ServiceResult> CreateAsync(int currentUserId, BinFormModel model);

    Task<BinEditModel?> GetForEditAsync(int currentUserId, int id);

    Task<ServiceResult> UpdateAsync(int currentUserId, int id, BinEditModel model);

    Task<ServiceResult> ToggleServiceAsync(int currentUserId, int id);

    Task<BinQrModel?> GetQrAsync(int currentUserId, int id);

    Task<ServiceResult> RegenerateQrAsync(int currentUserId, int id);
}
