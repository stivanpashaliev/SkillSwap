namespace SkillSwap.Web.ViewModels.Skill
{
    public class SkillQueryModel
    {
        public string? SearchTerm { get; set; }

        public int? CategoryId { get; set; }

        public int? Level { get; set; }

        public int CurrentPage { get; set; } = 1;

        public int SkillsPerPage { get; set; } = 6;

        public int TotalSkillsCount { get; set; }

        public IEnumerable<SkillViewModel> Skills { get; set; }
            = new List<SkillViewModel>();

        public IEnumerable<CategoryViewModel> Categories { get; set; }
            = new List<CategoryViewModel>();
    }
}