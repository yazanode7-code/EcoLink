using EcoLink.ViewModels.Users;

namespace EcoLink.Services.Interfaces;

public interface IUserService
{
    Task<IReadOnlyList<UserListItemModel>> GetAllAsync();

    Task<ServiceResult> CreateAsync(UserCreateModel model);

    Task<UserEditModel?> GetForEditAsync(int id);

    Task<ServiceResult> UpdateAsync(int id, UserEditModel model);
}