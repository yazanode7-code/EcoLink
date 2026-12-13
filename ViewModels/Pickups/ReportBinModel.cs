namespace EcoLink.ViewModels.Pickups;

// شو بتعرض صفحة المسح للموظف
public enum ReportBinState
{
    CanReport,          // جاهزة: بيطلع زر Report Full
    AlreadyReported,    // في طلب شغّال عليها
    OutOfService,       // الحاوية موقوفة
    NotAvailable        // كود غلط، فرع تاني، أو المادة مش جاهزة
}

public class ReportBinModel
{
    public string Code { get; set; } = string.Empty;
    public ReportBinState State { get; set; }

    // بيتعبّوا بس إذا الحاوية من فرع الموظف
    public string BranchName { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string LocationDescription { get; set; } = string.Empty;
}
