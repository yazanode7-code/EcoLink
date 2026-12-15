using EcoLink.Constants;
using EcoLink.Models;
using EcoLink.Repositories.Interfaces;
using EcoLink.Services.Interfaces;
using EcoLink.ViewModels.Products;
using Microsoft.AspNetCore.Identity;

namespace EcoLink.Services;

// منتجات المصنع (الجوائز) — القواعد مؤكدة من يزن 2026-12-15:
// - المصنع بيدير منتجاته: صورة، سعر بالنقاط، كمية. السعر والكمية بيتعدّلوا بأي وقت
// - حذف بس إذا ما إله طلبات، وإلا إخفاء (IsActive)
// - الأدمن بيشوف كل المنتجات (عرض بس)، مرتبة مصنع مصنع
public class ProductService : IProductService
{
    private const string ImageFolder = "products";

    private readonly IUnitOfWork _uow;
    private readonly UserManager<ApplicationUser> _userManager;
    private readonly IImageService _images;

    public ProductService(IUnitOfWork uow, UserManager<ApplicationUser> userManager, IImageService images)
    {
        _uow = uow;
        _userManager = userManager;
        _images = images;
    }

    // ───────────────────────── المصنع ─────────────────────────

    public async Task<IReadOnlyList<ProductListItemModel>> GetFactoryProductsAsync(int factoryUserId)
    {
        var factoryId = await GetFactoryIdOfAsync(factoryUserId);
        if (factoryId is null)
            return new List<ProductListItemModel>();

        var products = await _uow.FactoryProducts.FindAsync(p => p.FactoryId == factoryId);
        return await MapToListAsync(products);
    }

    public async Task<ProductFormModel?> GetForEditAsync(int factoryUserId, int productId)
    {
        var product = await GetOwnProductAsync(factoryUserId, productId);
        if (product is null)
            return null;

        return new ProductFormModel
        {
            Name = product.Name,
            Description = product.Description,
            PointsCost = product.PointsCost,
            StockQuantity = product.StockQuantity,
            CurrentImageUrl = product.ImageUrl
        };
    }

    public async Task<ServiceResult> CreateAsync(int factoryUserId, ProductFormModel model)
    {
        var factoryId = await GetFactoryIdOfAsync(factoryUserId);
        if (factoryId is null)
            return ServiceResult.Fail("Your account isn't linked to a factory.");

        var imageError = _images.Validate(model.Image);
        if (imageError is not null)
            return ServiceResult.Fail(imageError);

        var product = new FactoryProduct
        {
            FactoryId = factoryId.Value,   // من الداتابيس، مش من الفورم
            Name = model.Name.Trim(),
            Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim(),
            PointsCost = model.PointsCost,
            StockQuantity = model.StockQuantity,
            IsActive = true
        };

        if (model.Image is { Length: > 0 })
            product.ImageUrl = await _images.SaveAsync(model.Image, ImageFolder);

        await _uow.FactoryProducts.AddAsync(product);

        try
        {
            await _uow.CompleteAsync();
        }
        catch
        {
            _images.Delete(product.ImageUrl);   // الحفظ فشل ← ما نخلّي صورة يتيمة
            throw;
        }

        return ServiceResult.Success();
    }

    public async Task<ServiceResult> UpdateAsync(int factoryUserId, int productId, ProductFormModel model)
    {
        var product = await GetOwnProductAsync(factoryUserId, productId);
        if (product is null)
            return ServiceResult.Fail("Product not found.");

        var imageError = _images.Validate(model.Image);
        if (imageError is not null)
            return ServiceResult.Fail(imageError);

        // السعر والكمية بيتعدّلوا بأي وقت (الطلبات القديمة محفوظ فيها PointsSpent)
        product.Name = model.Name.Trim();
        product.Description = string.IsNullOrWhiteSpace(model.Description) ? null : model.Description.Trim();
        product.PointsCost = model.PointsCost;
        product.StockQuantity = model.StockQuantity;

        string? oldImage = null;
        if (model.Image is { Length: > 0 })
        {
            oldImage = product.ImageUrl;
            product.ImageUrl = await _images.SaveAsync(model.Image, ImageFolder);
        }

        await _uow.CompleteAsync();

        // القديمة بتنحذف بس بعد ما الحفظ نجح
        _images.Delete(oldImage);

        return ServiceResult.Success();
    }

    // إخفاء / إظهار (مسؤول الفرع ما بيشوف المخفي)
    public async Task<ServiceResult> ToggleActiveAsync(int factoryUserId, int productId)
    {
        var product = await GetOwnProductAsync(factoryUserId, productId);
        if (product is null)
            return ServiceResult.Fail("Product not found.");

        product.IsActive = !product.IsActive;
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    // حذف بس إذا ما إله طلبات
    public async Task<ServiceResult> DeleteAsync(int factoryUserId, int productId)
    {
        var product = await GetOwnProductAsync(factoryUserId, productId);
        if (product is null)
            return ServiceResult.Fail("Product not found.");

        if (await _uow.RewardOrders.AnyAsync(o => o.ProductId == productId))
            return ServiceResult.Fail("This product has orders, so it can't be deleted. Hide it instead.");

        _uow.FactoryProducts.Remove(product);   // Soft delete (AppDbContext)
        await _uow.CompleteAsync();

        return ServiceResult.Success();
    }

    // ───────────────────────── الأدمن ─────────────────────────

    public async Task<IReadOnlyList<ProductListItemModel>> GetAllAsync()
    {
        var products = await _uow.FactoryProducts.GetAllAsync();
        return await MapToListAsync(products);
    }

    // ───────────────────────── Helpers ─────────────────────────

    // رقم المصنع لحساب Factory (من الداتابيس)، أو null
    private async Task<int?> GetFactoryIdOfAsync(int userId)
    {
        var user = await _userManager.FindByIdAsync(userId.ToString());
        if (user?.FactoryId is not int factoryId)
            return null;

        return await _userManager.IsInRoleAsync(user, AppRoles.Factory) ? factoryId : null;
    }

    // المنتج tracked، بس إذا تابع لمصنع هالحساب (غير هيك = مش موجود)
    private async Task<FactoryProduct?> GetOwnProductAsync(int factoryUserId, int productId)
    {
        var factoryId = await GetFactoryIdOfAsync(factoryUserId);
        if (factoryId is null)
            return null;

        var product = await _uow.FactoryProducts.GetByIdAsync(productId);
        return product is null || product.FactoryId != factoryId ? null : product;
    }

    // منتجات ← كروت (أسماء المصانع + مين إله طلبات بدفعة وحدة). الترتيب: مصنع مصنع، بعدين الاسم
    private async Task<IReadOnlyList<ProductListItemModel>> MapToListAsync(IReadOnlyList<FactoryProduct> products)
    {
        if (products.Count == 0)
            return new List<ProductListItemModel>();

        var factoryNames = (await _uow.Factories.GetAllAsync()).ToDictionary(f => f.Id, f => f.Name);

        var ids = products.Select(p => p.Id).ToList();
        var withOrders = (await _uow.RewardOrders.FindAsync(o => ids.Contains(o.ProductId)))
            .Select(o => o.ProductId)
            .ToHashSet();

        return products
            .Select(p => new ProductListItemModel
            {
                Id = p.Id,
                FactoryName = factoryNames.GetValueOrDefault(p.FactoryId) ?? "—",
                Name = p.Name,
                Description = p.Description,
                ImageUrl = p.ImageUrl,
                PointsCost = p.PointsCost,
                StockQuantity = p.StockQuantity,
                IsActive = p.IsActive,
                HasOrders = withOrders.Contains(p.Id)
            })
            .OrderBy(p => p.FactoryName)
            .ThenBy(p => p.Name)
            .ToList();
    }
}
