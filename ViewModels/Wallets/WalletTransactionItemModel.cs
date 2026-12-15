using System.ComponentModel.DataAnnotations;
using EcoLink.Models.Enums;

namespace EcoLink.ViewModels.Wallets;

// سطر بسجل حركات المحفظة
public class WalletTransactionItemModel
{
    [Display(Name = "Date")]
    public DateTime Date { get; set; }

    [Display(Name = "Type")]
    public WalletTransactionType Type { get; set; }

    // بالداتابيس الرقم دايماً موجب، والإشارة من النوع: Earned/Refund (+) و Spent (−)
    [Display(Name = "Points")]
    public int Amount { get; set; }

    public bool IsPositive => Type != WalletTransactionType.Spent;

    // من وين إجت الحركة: طلب جمع (المادة + المكان) أو طلب جائزة (المنتج)
    [Display(Name = "Details")]
    public string Details { get; set; } = string.Empty;
}
