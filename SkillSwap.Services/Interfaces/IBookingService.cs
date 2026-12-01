using SkillSwap.Web.ViewModels.Booking;

namespace SkillSwap.Services.Interfaces
{
    public interface IBookingService
    {
        Task<int> CreateAsync(
            BookingFormModel model, string userId);

        Task<IEnumerable<BookingViewModel>>
            GetMyBookingsAsync(string userId);

        Task<IEnumerable<BookingViewModel>>
            GetReceivedBookingsAsync(string userId);

        Task<BookingViewModel?> GetByIdAsync(
            int id, string userId);

        Task<bool> ConfirmAsync(int id, string userId);

        Task<bool> RejectAsync(int id, string userId);

        Task<bool> CancelAsync(int id, string userId);

        Task<bool> CompleteAsync(int id, string userId);
    }
}