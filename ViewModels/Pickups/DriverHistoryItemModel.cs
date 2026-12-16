using System.ComponentModel.DataAnnotations;

namespace EcoLink.ViewModels.Pickups;

// مهمة خلّصها السائق: جمع (Completed) أو توصيل جائزة (Delivered)
public class DriverHistoryItemModel
{
    [Display(Name = "Date")]
    public DateTime Date { get; set; }

    public bool IsDelivery { get; set; }

    // جمع: اسم المادة | توصيل: المنتج × الكمية
    [Display(Name = "Task")]
    public string Title { get; set; } = string.Empty;

    [Display(Name = "Branch")]
    public string BranchName { get; set; } = string.Empty;

    // نقاط الجمع بس (التوصيل ما إله نقاط)
    [Display(Name = "Points")]
    public int? Points { get; set; }
}
