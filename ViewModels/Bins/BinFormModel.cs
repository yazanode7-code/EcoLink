using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EcoLink.ViewModels.Bins;

// إنشاء حاوية. ما في حقل حجم ولا نقاط: الحجم واحد للكل (appsettings)، والنقاط من المادة
public class BinFormModel
{
    // للأدمن العام بس. مسؤول الفرع: الفرع بيجي من حسابه (الـ Service بيفحص)
    [Display(Name = "Branch")]
    public int? BranchId { get; set; }

    [Required(ErrorMessage = "Please select a material type")]
    [Display(Name = "Material Type")]
    public int? MaterialTypeId { get; set; }

    [Required(ErrorMessage = "Location is required")]
    [StringLength(500)]
    [Display(Name = "Location")]
    public string LocationDescription { get; set; } = string.Empty;

    [ValidateNever] public IEnumerable<SelectListItem> BranchOptions { get; set; } = new List<SelectListItem>();
    [ValidateNever] public IEnumerable<SelectListItem> MaterialTypeOptions { get; set; } = new List<SelectListItem>();
}
