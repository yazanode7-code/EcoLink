namespace EcoLink.ViewModels.Dashboard;

public class BranchAdminDashboardModel
{
    public string BranchName { get; set; } = string.Empty;
    public int Balance { get; set; }

    // طلبات الجمع المفتوحة (Pending + Assigned)
    public int OpenPickups { get; set; }

    // طلبات الجوائز المفتوحة (Pending + Approved + OutForDelivery)
    public int OpenRewardOrders { get; set; }

    // الحاويات حسب الحالة
    public int BinsAvailable { get; set; }
    public int BinsReported { get; set; }
    public int BinsOutOfService { get; set; }
}
