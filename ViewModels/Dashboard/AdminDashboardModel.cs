namespace EcoLink.ViewModels.Dashboard;

public class AdminDashboardModel
{
    public int BranchesCount { get; set; }
    public int BinsCount { get; set; }
    public int FactoriesCount { get; set; }
    public int PendingPickups { get; set; }
    public int PendingRewardOrders { get; set; }

    // مجموع أرصدة كل الفروع
    public int TotalPoints { get; set; }

    public IReadOnlyList<TopBranchModel> TopBranches { get; set; } = new List<TopBranchModel>();
}

// سطر بجدول أفضل الفروع
public class TopBranchModel
{
    public int Id { get; set; }
    public string Name { get; set; } = string.Empty;
    public int Balance { get; set; }
    public int CompletedPickups { get; set; }
}
