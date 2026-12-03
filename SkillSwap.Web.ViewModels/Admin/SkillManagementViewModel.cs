namespace SkillSwap.Web.ViewModels.Admin
{
    public class SkillManagementViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string OwnerName { get; set; } = string.Empty;

        public string CategoryName { get; set; } = string.Empty;

        public int CreditCost { get; set; }

        public bool IsActive { get; set; }

        public int TotalBookings { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}