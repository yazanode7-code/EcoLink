using System.ComponentModel.DataAnnotations;

namespace EcoLink.ViewModels.RewardOrders;

// مهمة توصيل للسائق (بتطلع بصفحة My Task)
public class DeliveryTaskModel
{
    public int Id { get; set; }

    [Display(Name = "Branch")]
    public string BranchName { get; set; } = string.Empty;

    [Display(Name = "Address")]
    public string? BranchAddress { get; set; }

    [Display(Name = "Product")]
    public string ProductName { get; set; } = string.Empty;

    [Display(Name = "Qty")]
    public int Quantity { get; set; }
}
