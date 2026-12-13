using EcoLink.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EcoLink.ViewModels.Pickups;

// صفحة طلبات المصنع: الطلبات + الفلتر + السواقين المتاحين للتعيين
public class FactoryPickupsPageModel
{
    public PickupStatus? StatusFilter { get; set; }
    public IReadOnlyList<FactoryPickupListItemModel> Items { get; set; } = new List<FactoryPickupListItemModel>();
    public IEnumerable<SelectListItem> AvailableDrivers { get; set; } = new List<SelectListItem>();
}
