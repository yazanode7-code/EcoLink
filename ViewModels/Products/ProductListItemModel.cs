using System.ComponentModel.DataAnnotations;

namespace EcoLink.ViewModels.Products;

// كرت منتج (صفحة المصنع + صفحة الأدمن)
public class ProductListItemModel
{
    public int Id { get; set; }

    [Display(Name = "Factory")]
    public string FactoryName { get; set; } = string.Empty;

    [Display(Name = "Product Name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Description")]
    public string? Description { get; set; }

    public string? ImageUrl { get; set; }

    [Display(Name = "Points Cost")]
    public int PointsCost { get; set; }

    [Display(Name = "Stock")]
    public int StockQuantity { get; set; }

    [Display(Name = "Visible")]
    public bool IsActive { get; set; }

    // إله طلبات ← ما بينحذف، بس بينخفى
    public bool HasOrders { get; set; }

    public bool InStock => StockQuantity > 0;
}
