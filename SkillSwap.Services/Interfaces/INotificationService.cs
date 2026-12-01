using SkillSwap.Web.ViewModels.Notification;

namespace SkillSwap.Services.Interfaces
{
    public interface INotificationService
    {
        Task CreateAsync(string userId, string message);

        Task<IEnumerable<NotificationViewModel>>
            GetMyNotificationsAsync(string userId);

        Task<int> GetUnreadCountAsync(string userId);

        Task<bool> MarkAsReadAsync(int id, string userId);

        Task<int> MarkAllAsReadAsync(string userId);
    }
}