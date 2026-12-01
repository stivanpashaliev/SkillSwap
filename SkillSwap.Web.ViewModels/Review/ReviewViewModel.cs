namespace SkillSwap.Web.ViewModels.Review
{
    public class ReviewViewModel
    {
        public int Id { get; set; }

        public int BookingId { get; set; }

        public int SkillId { get; set; }

        public string SkillTitle { get; set; } = string.Empty;

        public string ReviewerId { get; set; } = string.Empty;

        public string ReviewerName { get; set; } = string.Empty;

        public int Rating { get; set; }

        public string? Comment { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}