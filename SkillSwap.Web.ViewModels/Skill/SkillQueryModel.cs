using System.ComponentModel.DataAnnotations;

using static SkillSwap.Common.EntityValidationConstants.Skill;

namespace SkillSwap.Web.ViewModels.Skill
{
    public class SkillQueryModel
    {
        [StringLength(SearchTermMaxLength)]
        public string? SearchTerm { get; set; }

        [Range(1, int.MaxValue)]
        public int? CategoryId { get; set; }

        [Range(0, 3)]
        public int? Level { get; set; }

        [Range(1, int.MaxValue)]
        public int CurrentPage { get; set; } = 1;

        [Range(1, MaxSkillsPerPage)]
        public int SkillsPerPage { get; set; } = 6;

        public int TotalSkillsCount { get; set; }

        public IEnumerable<SkillViewModel> Skills { get; set; }
            = new List<SkillViewModel>();

        public IEnumerable<CategoryViewModel> Categories { get; set; }
            = new List<CategoryViewModel>();
    }
}