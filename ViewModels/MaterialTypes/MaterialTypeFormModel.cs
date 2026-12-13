using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EcoLink.ViewModels.MaterialTypes;

public class MaterialTypeFormModel
{
    [ValidateNever]
    [Display(Name = "Material")]
    public string Name { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a factory")]
    [Display(Name = "Factory")]
    public int? FactoryId { get; set; }

    [Required(ErrorMessage = "Points are required")]
    [Range(1, 100000, ErrorMessage = "Points must be between 1 and 100,000")]
    [Display(Name = "Points per Pickup")]
    public int? PointsPerPickup { get; set; }

    [ValidateNever]
    public IEnumerable<SelectListItem> FactoryOptions { get; set; } = new List<SelectListItem>();
}
