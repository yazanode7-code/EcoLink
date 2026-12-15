using System.ComponentModel.DataAnnotations;

namespace EcoLink.ViewModels.Wallets;

// صفحة محفظة الفرع: الرصيد + السجل
public class BranchWalletModel
{
    [Display(Name = "Branch")]
    public string BranchName { get; set; } = string.Empty;

    [Display(Name = "Balance")]
    public int Balance { get; set; }

    public IReadOnlyList<WalletTransactionItemModel> Transactions { get; set; } = new List<WalletTransactionItemModel>();
}
