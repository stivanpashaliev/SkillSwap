using System.ComponentModel.DataAnnotations;

namespace SkillSwap.Web.ViewModels.Booking
{
    public class BookingFormModel
    {
        [Range(1, int.MaxValue)]
        public int SkillId { get; set; }

        [Required]
        [Display(Name = "Scheduled date and time (UTC)")]
        public DateTime ScheduledAt { get; set; }
    }
}