using System.ComponentModel.DataAnnotations;

using static SkillSwap.Common.EntityValidationConstants.Review;

namespace SkillSwap.Data.Models
{
    public class Review
    {
        [Key]
        public int Id { get; set; }

        public int BookingId { get; set; }

        public Booking Booking { get; set; } = null!;

        [Range(MinRating, MaxRating)]
        public int Rating { get; set; }

        [MaxLength(CommentMaxLength)]
        public string? Comment { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}