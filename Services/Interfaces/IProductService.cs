using EcoLink.ViewModels.Products;

namespace EcoLink.Services.Interfaces;

public interface IProductService
{
    // ───── المصنع: منتجاته بس (المصنع من الداتابيس) ─────
    Task<IReadOnlyList<ProductListItemModel>> GetFactoryProductsAsync(int factoryUserId);
    Task<ProductFormModel?> GetForEditAsync(int factoryUserId, int productId);
    Task<ServiceResult> CreateAsync(int factoryUserId, ProductFormModel model);
    Task<ServiceResult> UpdateAsync(int factoryUserId, int productId, ProductFormModel model);
    Task<ServiceResult> ToggleActiveAsync(int factoryUserId, int productId);
    Task<ServiceResult> DeleteAsync(int factoryUserId, int productId);

    // ───── الأدمن: كل المنتجات (عرض بس) ─────
    Task<IReadOnlyList<ProductListItemModel>> GetAllAsync();
}
