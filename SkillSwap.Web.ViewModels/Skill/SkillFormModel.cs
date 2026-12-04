using System.ComponentModel.DataAnnotations;

using static SkillSwap.Common.EntityValidationConstants.Skill;

namespace SkillSwap.Web.ViewModels.Skill
{
    public class SkillFormModel
    {
        [Required]
        [StringLength(TitleMaxLength, MinimumLength = TitleMinLength)]
        public string Title { get; set; } = string.Empty;

        [Required]
        [StringLength(DescriptionMaxLength,
            MinimumLength = DescriptionMinLength)]
        public string Description { get; set; } = string.Empty;

        [Range(0, 3)]
        public int Level { get; set; }

        [Range(MinCreditCost, MaxCreditCost)]
        [Display(Name = "Credit cost")]
        public int CreditCost { get; set; }

        [Range(MinDurationMinutes, MaxDurationMinutes)]
        [Display(Name = "Duration in minutes")]
        public int DurationMinutes { get; set; }

        [Range(1, int.MaxValue)]
        [Display(Name = "Category")]
        public int CategoryId { get; set; }

        public IEnumerable<CategoryViewModel> Categories { get; set; }
            = new List<CategoryViewModel>();
    }
}