using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc.ModelBinding.Validation;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EcoLink.ViewModels.Users;

public class UserCreateModel
{
    // ───── للكل ─────
    [Required(ErrorMessage = "Full name is required")]
    [StringLength(255)]
    [Display(Name = "Full Name")]
    public string FullName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Email is required")]
    [EmailAddress(ErrorMessage = "Invalid email format")]
    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Phone(ErrorMessage = "Invalid phone number")]
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }

    [Required(ErrorMessage = "Password is required")]
    [StringLength(100, MinimumLength = 8, ErrorMessage = "Password must be at least 8 characters")]
    [DataType(DataType.Password)]
    [Display(Name = "Password")]
    public string Password { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please confirm the password")]
    [Compare(nameof(Password), ErrorMessage = "Passwords do not match")]
    [DataType(DataType.Password)]
    [Display(Name = "Confirm Password")]
    public string ConfirmPassword { get; set; } = string.Empty;

    [Required(ErrorMessage = "Please select a role")]
    [Display(Name = "Role")]
    public string Role { get; set; } = string.Empty;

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


    [ValidateNever] public IEnumerable<SelectListItem> RoleOptions { get; set; } = new List<SelectListItem>();
    [ValidateNever] public IEnumerable<SelectListItem> BranchOptions { get; set; } = new List<SelectListItem>();
    [ValidateNever] public IEnumerable<SelectListItem> FactoryOptions { get; set; } = new List<SelectListItem>();
}