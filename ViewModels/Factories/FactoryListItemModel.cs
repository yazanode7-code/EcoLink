using System.ComponentModel.DataAnnotations;

namespace EcoLink.ViewModels.Factories;

public class FactoryListItemModel
{
    public int Id { get; set; }

    [Display(Name = "Factory Name")]
    public string Name { get; set; } = string.Empty;

    [Display(Name = "Phone")]
    public string? PhoneNumber { get; set; }

    [Display(Name = "Address")]
    public string? Address { get; set; }

    [Display(Name = "Materials")]
    public int MaterialTypesCount { get; set; }

    [Display(Name = "Users")]
    public int UsersCount { get; set; }
}