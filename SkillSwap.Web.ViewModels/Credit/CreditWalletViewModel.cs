namespace SkillSwap.Web.ViewModels.Credit
{
    public class CreditWalletViewModel
    {
        public int Balance { get; set; }

        public IEnumerable<CreditTransactionViewModel>
            Transactions
        { get; set; }
                = new List<CreditTransactionViewModel>();
    }
}