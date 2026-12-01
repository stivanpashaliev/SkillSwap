using SkillSwap.Data.Models;
using SkillSwap.Web.ViewModels.Credit;

namespace SkillSwap.Services.Interfaces
{
    public interface ICreditService
    {
        Task<int> GetBalanceAsync(string userId);

        Task<CreditWalletViewModel> GetWalletAsync(
            string userId);

        Task ReserveAsync(Booking booking);

        Task ReleaseAsync(Booking booking);

        Task RefundAsync(Booking booking);
    }
}