namespace EcoLink.ViewModels.Bins;

public class BinQrModel
{
    public int Id { get; set; }
    public string BranchName { get; set; } = string.Empty;
    public string MaterialName { get; set; } = string.Empty;
    public string LocationDescription { get; set; } = string.Empty;
    public string QRCode { get; set; } = string.Empty;

    // بيعبّيه الـ Controller (لأنه رابط HTTP)
    public string ReportUrl { get; set; } = string.Empty;
}
