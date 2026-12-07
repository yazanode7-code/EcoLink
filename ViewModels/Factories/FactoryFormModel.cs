using System.ComponentModel.DataAnnotations;

namespace EcoLink.ViewModels.Factories;

public class FactoryFormModel
{
    [Required(ErrorMessage = "Factory name is required")]
    [StringLength(255, ErrorMessage = "Name can't be longer than 255 characters")]
    [Display(Name = "Factory Name")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "Address can't be longer than 500 characters")]
    [Display(Name = "Address")]
    public string? Address { get; set; }

    [StringLength(50)]
    [Phone(ErrorMessage = "Invalid phone number")]
    [Display(Name = "Phone Number")]
    public string? PhoneNumber { get; set; }
}