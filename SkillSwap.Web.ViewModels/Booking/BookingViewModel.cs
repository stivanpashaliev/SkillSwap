namespace SkillSwap.Web.ViewModels.Booking
{
    public class BookingViewModel
    {
        public int Id { get; set; }

        public int SkillId { get; set; }

        public string SkillTitle { get; set; } = string.Empty;

        public string OwnerId { get; set; } = string.Empty;

        public string OwnerName { get; set; } = string.Empty;

        public string LearnerId { get; set; } = string.Empty;

        public string LearnerName { get; set; } = string.Empty;

        public DateTime ScheduledAt { get; set; }

        public DateTime CreatedAt { get; set; }

        public string Status { get; set; } = string.Empty;

        public int CreditCost { get; set; }

        public int DurationMinutes { get; set; }
    }
}