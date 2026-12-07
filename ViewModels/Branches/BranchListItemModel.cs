using System.ComponentModel.DataAnnotations;

namespace EcoLink.ViewModels.Branches
{
    public class BranchListItemModel
    {
        public int Id { get; set; }
        public string Name { get; set; } =string.Empty;
        public string? Address { get; set; }
        public int BinsCount { get; set; }


        [Display(Name = "Balance")]
        public int? Balance { get; set; }
    }
}
