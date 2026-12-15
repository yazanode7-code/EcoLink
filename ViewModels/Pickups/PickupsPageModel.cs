using EcoLink.Models.Enums;

namespace EcoLink.ViewModels.Pickups;

// صفحة وحدة (List.cshtml) بتخدم مسؤول الفرع والأدمن
public class PickupsPageModel
{
    public string Title { get; set; } = "Pickup Requests";

    // اسم الأكشن عشان روابط التبويبات (Branch أو All)
    public string ActionName { get; set; } = string.Empty;

    public PickupStatus? StatusFilter { get; set; }

    // الأدمن بيشوف عمود الفرع، مسؤول الفرع لأ (كله فرعه)
    public bool ShowBranch { get; set; }

    // مسؤول الفرع بس بيلغي
    public bool CanCancel { get; set; }

    public IReadOnlyList<PickupListItemModel> Items { get; set; } = new List<PickupListItemModel>();
}
