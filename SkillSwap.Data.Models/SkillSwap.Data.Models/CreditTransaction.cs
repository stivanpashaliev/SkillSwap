using System.ComponentModel.DataAnnotations;
using SkillSwap.Data.Models.Enums;

namespace SkillSwap.Data.Models
{
    public class CreditTransaction
    {
        [Key]
        public int Id { get; set; }

        [Required]
        public string UserId { get; set; } = null!;

        public ApplicationUser User { get; set; } = null!;

        public int Amount { get; set; }

        public TransactionType Type { get; set; }

        public int? BookingId { get; set; }

        public Booking? Booking { get; set; }

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}