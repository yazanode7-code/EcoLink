using System.ComponentModel.DataAnnotations;

namespace EcoLink.ViewModels.MaterialTypes;

public class MaterialTypeListItemModel
{
    public int Id { get; set; }

    [Display(Name = "Material")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Factory")]
    public string? FactoryName { get; set; }

    [Display(Name = "Bins")]
    public int BinsCount { get; set; }
}