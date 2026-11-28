using System.ComponentModel.DataAnnotations;

using static SkillSwap.Common.EntityValidationConstants.Category;

namespace SkillSwap.Data.Models
{
    public class Category
    {
        [Key]
        public int Id { get; set; }

        [Required]
        [MaxLength(NameMaxLength)]
        public string Name { get; set; } = null!;

        [MaxLength(DescriptionMaxLength)]
        public string? Description { get; set; }

        public ICollection<Skill> Skills { get; set; }
            = new HashSet<Skill>();
    }
}