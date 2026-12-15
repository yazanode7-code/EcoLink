using EcoLink.ViewModels.Products;

namespace EcoLink.ViewModels.RewardOrders;

// كتالوج الجوائز لمسؤول الفرع: رصيده + المنتجات الظاهرة (مصنع مصنع)
public class CatalogPageModel
{
    public string BranchName { get; set; } = string.Empty;

    public int Balance { get; set; }

    public IReadOnlyList<ProductListItemModel> Products { get; set; } = new List<ProductListItemModel>();
}
