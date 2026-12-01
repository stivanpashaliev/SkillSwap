namespace SkillSwap.Web.ViewModels.Credit
{
    public class CreditTransactionViewModel
    {
        public int Id { get; set; }

        public int Amount { get; set; }

        public string Type { get; set; } = string.Empty;

        public int? BookingId { get; set; }

        public string? SkillTitle { get; set; }

        public DateTime CreatedAt { get; set; }
    }
}