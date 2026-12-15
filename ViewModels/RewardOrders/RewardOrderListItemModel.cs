using System.ComponentModel.DataAnnotations;
using EcoLink.Models.Enums;

namespace EcoLink.ViewModels.RewardOrders;

// سطر طلب جائزة (مسؤول الفرع، المصنع، الأدمن)
public class RewardOrderListItemModel
{
    public int Id { get; set; }

    [Display(Name = "Ordered")]
    public DateTime OrderedAt { get; set; }

    [Display(Name = "Branch")]
    public string BranchName { get; set; } = string.Empty;

    [Display(Name = "Factory")]
    public string FactoryName { get; set; } = string.Empty;

    [Display(Name = "Product")]
    public string ProductName { get; set; } = string.Empty;

    [Display(Name = "Qty")]
    public int Quantity { get; set; }

    [Display(Name = "Points")]
    public int PointsSpent { get; set; }

    [Display(Name = "Status")]
    public RewardOrderStatus Status { get; set; }

    [Display(Name = "Driver")]
    public string? DriverName { get; set; }

    [Display(Name = "Reject Reason")]
    public string? RejectReason { get; set; }

    [Display(Name = "Delivered")]
    public DateTime? DeliveredDate { get; set; }
}
