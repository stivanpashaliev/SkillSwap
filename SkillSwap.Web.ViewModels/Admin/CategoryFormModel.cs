using System.ComponentModel.DataAnnotations;

using static SkillSwap.Common.EntityValidationConstants.Category;

namespace SkillSwap.Web.ViewModels.Admin
{
    public class CategoryFormModel
    {
        [Required]
        [StringLength(NameMaxLength, MinimumLength = 2)]
        public string Name { get; set; } = string.Empty;

        [StringLength(DescriptionMaxLength)]
        public string? Description { get; set; }
    }
}