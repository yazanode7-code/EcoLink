using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EcoLink.ViewModels.Users;

public class UserEditModel
{
    // ───── للعرض بس ─────
    [ValidateNever]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [ValidateNever]
    [Display(Name = "Role")]
    public string Role { get; set; } = string.Empty;

    // ───── قابل للتعديل ─────
    [Required(ErrorMessage = "Full name is required")]
    [StringLength(255)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Invalid phone number")]
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "Branch")]
    public int? BranchId { get; set; }

    [Display(Name = "Factory")]
    public int? FactoryId { get; set; }

    [StringLength(50)]
    [Display(Name = "License Number")]
    public string? LicenseNumber { get; set; }

    [StringLength(20)]
    [Display(Name = "Vehicle Plate")]
    public string? VehiclePlate { get; set; }

    // ───── خيارات القوائم ─────
    [ValidateNever] public IEnumerable<SelectListItem> BranchOptions { get; set; } = new List<SelectListItem>();
    [ValidateNever] public IEnumerable<SelectListItem> FactoryOptions { get; set; } = new List<SelectListItem>();
}