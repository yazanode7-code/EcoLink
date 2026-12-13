using System.ComponentModel.DataAnnotations;

namespace EcoLink.ViewModels.MaterialTypes;

public class MaterialTypeListItemModel
{
    public int Id { get; set; }

    [Display(Name = "Material")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Factory")]
    public string? FactoryName { get; set; }

    [Display(Name = "Points per Pickup")]
    public int PointsPerPickup { get; set; }

    [Display(Name = "Bins")]
    public int BinsCount { get; set; }

    // جاهزة تنستخدم لحاويات؟ (إلها مصنع ونقاط)
    public bool IsReady => FactoryName is not null && PointsPerPickup > 0;
}
