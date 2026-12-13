using System.ComponentModel.DataAnnotations;
using EcoLink.Models.Enums;

namespace EcoLink.ViewModels.Pickups;

public class FactoryPickupListItemModel
{
    public int Id { get; set; }

    [Display(Name = "Reported")]
    public DateTime ReportedAt { get; set; }

    [Display(Name = "Branch")]
    public string BranchName { get; set; } = string.Empty;

    [Display(Name = "Material")]
    public string MaterialName { get; set; } = string.Empty;

    [Display(Name = "Location")]
    public string LocationDescription { get; set; } = string.Empty;

    [Display(Name = "Status")]
    public PickupStatus Status { get; set; }

    [Display(Name = "Driver")]
    public string? DriverName { get; set; }

    // آخر سبب إرجاع من سائق (بيطلع بس والطلب Pending)
    [Display(Name = "Returned")]
    public string? ReturnReason { get; set; }
}
