using System.ComponentModel.DataAnnotations;

namespace EcoLink.ViewModels.Pickups;

// المهمة الحالية للسائق (وحدة بس بنفس الوقت)
public class DriverTaskModel
{
    public int Id { get; set; }

    [Display(Name = "Reported")]
    public DateTime ReportedAt { get; set; }

    [Display(Name = "Branch")]
    public string BranchName { get; set; } = string.Empty;

    [Display(Name = "Location")]
    public string LocationDescription { get; set; } = string.Empty;

    [Display(Name = "Material")]
    public string MaterialName { get; set; } = string.Empty;

    // للعرض بس: النقاط الفعلية بتنحسب لحظة Collected
    [Display(Name = "Points")]
    public int Points { get; set; }
}
