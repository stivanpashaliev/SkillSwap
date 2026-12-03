
namespace SkillSwap.Web.ViewModels.Admin
{
    public class DashboardViewModel
    {
        public int TotalUsers { get; set; }

        public int TotalSkills { get; set; }

        public int ActiveSkills { get; set; }

        public int InactiveSkills { get; set; }

        public int TotalCategories { get; set; }

        public int TotalBookings { get; set; }

        public int PendingBookings { get; set; }

        public int ConfirmedBookings { get; set; }

        public int CompletedBookings { get; set; }

        public int CancelledBookings { get; set; }

        public int RejectedBookings { get; set; }

        public int TotalReviews { get; set; }

        public long TotalCredits { get; set; }
    }
}
