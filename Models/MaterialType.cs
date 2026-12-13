using EcoLink.Models.Common;
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace EcoLink.Models;

[Index(nameof(Name), IsUnique = true)]
public class MaterialType : BaseEntity
{
    [Required(ErrorMessage = "Name is required")]
    [StringLength(100)]
    [Display(Name = "Name")]
    public string Name { get; set; } = string.Empty;
    [Display(Name = "Factory")]
    public int? FactoryId { get; set; }

    [ForeignKey(nameof(FactoryId))]
    [DeleteBehavior(DeleteBehavior.Restrict)]
    public Factory? Factory { get; set; }

    [Display(Name = "Active")]
    public bool IsActive { get; set; } = true;



    [Range(0, 100000)]
    [Display(Name = "Points per Pickup")]
    public int PointsPerPickup { get; set; }



    public ICollection<Bin> Bins { get; set; } = new List<Bin>();
}
