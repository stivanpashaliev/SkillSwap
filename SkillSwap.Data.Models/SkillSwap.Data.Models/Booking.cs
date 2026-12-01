using System.ComponentModel.DataAnnotations;
using SkillSwap.Data.Models.Enums;

namespace SkillSwap.Data.Models
{
    public class Booking
    {
        [Key]
        public int Id { get; set; }

        public int SkillId { get; set; }

        public Skill Skill { get; set; } = null!;

        [Required]
        public string LearnerId { get; set; } = null!;

        public ApplicationUser Learner { get; set; } = null!;

        public DateTime ScheduledAt { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public BookingStatus Status { get; set; }
            = BookingStatus.Pending;

        public int CreditCost { get; set; }

        public int DurationMinutes { get; set; }

        public Review? Review { get; set; }
    }
}