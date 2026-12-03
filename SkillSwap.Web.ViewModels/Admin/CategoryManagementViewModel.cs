namespace SkillSwap.Web.ViewModels.Admin
{
    public class CategoryManagementViewModel
    {
        public int Id { get; set; }

        public string Name { get; set; } = string.Empty;

        public string? Description { get; set; }

        public int TotalSkills { get; set; }

        public int ActiveSkills { get; set; }
    }
}