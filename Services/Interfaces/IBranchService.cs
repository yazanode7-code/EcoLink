using EcoLink.ViewModels.Branches;
using EcoLink.ViewModels.Common;

namespace EcoLink.Services.Interfaces
{
    public interface IBranchService
    {
        Task<IReadOnlyList<BranchListItemModel>> GetAllAsync();

        Task<BranchFormModel?> GetForEditAsync(int id);

        Task<ServiceResult> CreateAsync(BranchFormModel model);

        Task<ServiceResult> UpdateAsync(int id, BranchFormModel model);

        Task<ServiceResult> DeleteAsync(int id);
        Task<IReadOnlyList<LookupItemModel>> GetLookupAsync();
    }
}
