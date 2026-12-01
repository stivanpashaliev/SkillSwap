namespace SkillSwap.Web.ViewModels.Skill
{
    public class SkillViewModel
    {
        public int Id { get; set; }

        public string Title { get; set; } = string.Empty;

        public string Description { get; set; } = string.Empty;

        public string Level { get; set; } = string.Empty;

        public int CreditCost { get; set; }

        public int DurationMinutes { get; set; }

        public string CategoryName { get; set; } = string.Empty;

        public string OwnerId { get; set; } = string.Empty;

        public string OwnerName { get; set; } = string.Empty;

        public bool IsActive { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}