using System.ComponentModel.DataAnnotations;
using EcoLink.Models.Enums;

namespace EcoLink.ViewModels.Pickups;

// سطر بجدول الطلبات لمسؤول الفرع والأدمن
public class PickupListItemModel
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

    [Display(Name = "Factory")]
    public string FactoryName { get; set; } = string.Empty;

    [Display(Name = "Driver")]
    public string? DriverName { get; set; }

    [Display(Name = "Status")]
    public PickupStatus Status { get; set; }

    [Display(Name = "Points")]
    public int PointsEarned { get; set; }

    [Display(Name = "Completed")]
    public DateTime? CompletedDate { get; set; }

    public bool CanCancel => Status == PickupStatus.Pending;
}
