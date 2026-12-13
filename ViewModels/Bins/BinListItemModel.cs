using System.ComponentModel.DataAnnotations;
using EcoLink.Models.Enums;

namespace EcoLink.ViewModels.Bins;

public class BinListItemModel
{
    public int Id { get; set; }

    [Display(Name = "Branch")]
    public string BranchName { get; set; } = string.Empty;

    [Display(Name = "Material")]
    public string MaterialName { get; set; } = string.Empty;

    [Display(Name = "Location")]
    public string LocationDescription { get; set; } = string.Empty;

    // من المادة
    [Display(Name = "Points")]
    public int PointsPerPickup { get; set; }

    [Display(Name = "Status")]
    public BinStatus Status { get; set; }
}
