using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;

namespace EcoLink.ViewModels.Products;

// فورم إضافة / تعديل منتج (المصنع)
public class ProductFormModel
{
    [Required(ErrorMessage = "Product name is required")]
    [StringLength(255, ErrorMessage = "Name can't be longer than 255 characters")]
    [Display(Name = "Product Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "Description can't be longer than 1000 characters")]
    [Display(Name = "Description")]
    public string? Description { get; set; }

    [Range(1, 1_000_000, ErrorMessage = "Points cost must be between 1 and 1,000,000")]
    [Display(Name = "Points Cost")]
    public int PointsCost { get; set; }

    [Range(0, 100_000, ErrorMessage = "Stock must be between 0 and 100,000")]
    [Display(Name = "Stock Quantity")]
    public int StockQuantity { get; set; }

    // الصورة اختيارية: بالتعديل إذا ما اختار صورة جديدة، القديمة بتضل
    [Display(Name = "Image")]
    public IFormFile? Image { get; set; }

    // للعرض بصفحة التعديل بس (السيرفس ما بيقرأها)
    [ValidateNever]
    public string? CurrentImageUrl { get; set; }
}
