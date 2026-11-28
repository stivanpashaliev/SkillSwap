using System.ComponentModel.DataAnnotations;

namespace SkillSwap.Data.Models
{
    public class Favorite
    {
        [Required]
        public string UserId { get; set; } = null!;

        public ApplicationUser User { get; set; } = null!;

        public int SkillId { get; set; }

        public Skill Skill { get; set; } = null!;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
    }
}