using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EcoLink.ViewModels.Bins;

// التعديل: المادة والمكان بس. الفرع ثابت
public class BinEditModel
{
    // ───── للعرض بس ─────
    [ValidateNever]
    [Display(Name = "Branch")]
    public string BranchName { get; set; } = string.Empty;

    // ───── قابل للتعديل ─────
    [Required(ErrorMessage = "Please select a material type")]
    [Display(Name = "Material Type")]
    public int? MaterialTypeId { get; set; }

    [Required(ErrorMessage = "Location is required")]
    [StringLength(500)]
    [Display(Name = "Location")]
    public string LocationDescription { get; set; } = string.Empty;

    [ValidateNever] public IEnumerable<SelectListItem> MaterialTypeOptions { get; set; } = new List<SelectListItem>();
}
