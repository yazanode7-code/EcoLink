using System.ComponentModel.DataAnnotations;

namespace EcoLink.ViewModels.Users;

public class UserListItemModel
{
    public int Id { get; set; }

    [Display(Name = "Name")]
    public string FullName { get; set; } = string.Empty;

    [Display(Name = "Email")]
    public string Email { get; set; } = string.Empty;

    [Display(Name = "Role")]
    public string Role { get; set; } = string.Empty;

    [Display(Name = "Branch / Factory")]
    public string? Workplace { get; set; }

    [Display(Name = "Status")]
    public bool IsActive { get; set; }
}