using System.ComponentModel.DataAnnotations;

namespace SkillSwap.Web.ViewModels.Review
{
    public class ReviewFormModel
    {
        [Range(1, int.MaxValue)]
        public int BookingId { get; set; }

        [Required]
        [Range(1, 5)]
        public int Rating { get; set; }

        [StringLength(1000)]
        public string? Comment { get; set; }
    }
}