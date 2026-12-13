using System.ComponentModel.DataAnnotations;

namespace EcoLink.ViewModels.Users;

public class FactoryDriverListItemModel
{
    public int Id { get; set; }

    [Display(Name = "Name")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Phone")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "License")]
    public string? LicenseNumber { get; set; }

    [Display(Name = "Plate")]
    public string? VehiclePlate { get; set; }

    [Display(Name = "Status")]
    public bool IsActive { get; set; }

    // زر المصنع: بالدوام ولا لأ (Drivers.IsAvailable)
    [Display(Name = "On Duty")]
    public bool IsOnDuty { get; set; }
}