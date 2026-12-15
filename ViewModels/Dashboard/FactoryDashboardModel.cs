namespace EcoLink.ViewModels.Dashboard;

public class FactoryDashboardModel
{
    public string FactoryName { get; set; } = string.Empty;

    // بدها سائق
    public int PendingPickups { get; set; }

    // بدها موافقة / رفض
    public int PendingRewardOrders { get; set; }

    // موافق عليها وبدها سائق
    public int ApprovedRewardOrders { get; set; }

    // السواقين
    public int DriversTotal { get; set; }
    public int DriversOnDuty { get; set; }
    public int DriversBusy { get; set; }
    public int DriversFree { get; set; }

    // منتجات ظاهرة كميتها صفر
    public int OutOfStockProducts { get; set; }
}
