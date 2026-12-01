using SkillSwap.Web.ViewModels.Review;

namespace SkillSwap.Services.Interfaces
{
    public interface IReviewService
    {
        Task<int> CreateAsync(
            ReviewFormModel model, string userId);

        Task<bool> CanReviewAsync(
            int bookingId, string userId);

        Task<bool> ExistsAsync(int bookingId);

        Task<IEnumerable<ReviewViewModel>>
            GetBySkillIdAsync(int skillId);

        Task<IEnumerable<ReviewViewModel>>
            GetByOwnerIdAsync(string ownerId);

        Task<IEnumerable<ReviewViewModel>>
            GetMyReviewsAsync(string userId);

        Task<ReviewSummaryViewModel>
            GetSkillSummaryAsync(int skillId);

        Task<ReviewSummaryViewModel>
            GetOwnerSummaryAsync(string ownerId);
    }
}