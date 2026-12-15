using EcoLink.Models.Enums;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace EcoLink.ViewModels.RewardOrders;

// صفحة وحدة (List.cshtml) لمسؤول الفرع والمصنع والأدمن
public class RewardOrdersPageModel
{
    public string Title { get; set; } = "Reward Orders";

    // اسم الأكشن عشان روابط التبويبات (Branch / Factory / All)
    public string ActionName { get; set; } = string.Empty;

    public RewardOrderStatus? StatusFilter { get; set; }

    public bool ShowBranch { get; set; }
    public bool ShowFactory { get; set; }

    // مين شو بيقدر يعمل بهالصفحة
    public bool CanCancel { get; set; }    // مسؤول الفرع
    public bool CanManage { get; set; }    // المصنع: موافقة / رفض / تعيين سائق

    public IReadOnlyList<RewardOrderListItemModel> Items { get; set; } = new List<RewardOrderListItemModel>();

    // للمصنع: السواقين الفاضيين
    public List<SelectListItem> AvailableDrivers { get; set; } = new();
}
