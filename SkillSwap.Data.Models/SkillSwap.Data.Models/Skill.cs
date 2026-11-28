using SkillSwap.Data.Models.Enums;
using System.ComponentModel.DataAnnotations;
using static SkillSwap.Common.EntityValidationConstants.Skill;

namespace SkillSwap.Data.Models
{
    public class Skill
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(TitleMaxLength)]
        public string Title { get; set; } = null!;

        [Required]
        [MaxLength(DescriptionMaxLength)]
        public string Description { get; set; } = null!;

        public SkillLevel Level { get; set; }

        [Range(MinCreditCost, MaxCreditCost)]
        public int CreditCost { get; set; }

        public int DurationMinutes { get; set; }

        public bool IsActive { get; set; } = true;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public int CategoryId { get; set; }

        public Category Category { get; set; } = null!;

        [Required]
        public string OwnerId { get; set; } = null!;

        public ApplicationUser Owner { get; set; } = null!;

        public ICollection<Booking> Bookings { get; set; } 
            = new HashSet<Booking>();

        public ICollection<Favorite> Favorites { get; set; }
            = new HashSet<Favorite>();
    }
}