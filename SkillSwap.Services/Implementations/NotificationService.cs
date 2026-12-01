using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

using SkillSwap.Data;
using SkillSwap.Data.Models;
using SkillSwap.Services.Interfaces;
using SkillSwap.Web.ViewModels.Notification;

namespace SkillSwap.Services.Implementations
{
    public class NotificationService : INotificationService
    {
        private readonly ApplicationDbContext dbContext;

        public NotificationService(
            ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task CreateAsync(
            string userId, string message)
        {
            message = message?.Trim() ?? string.Empty;

            if (string.IsNullOrWhiteSpace(message) ||
                message.Length > 500)
            {
                throw new ValidationException(
                    "Invalid notification message.");
            }

            bool userExists = await dbContext.Users
                .AnyAsync(u => u.Id == userId);

            if (!userExists)
            {
                throw new InvalidOperationException(
                    "The specified user does not exist.");
            }

            Notification notification = new Notification
            {
                UserId = userId,
                Message = message,
                IsRead = false,
                CreatedAt = DateTime.UtcNow
            };

            dbContext.Notifications.Add(notification);

            await dbContext.SaveChangesAsync();
        }

        public async Task<IEnumerable<NotificationViewModel>>
            GetMyNotificationsAsync(string userId)
        {
            return await dbContext.Notifications
                .AsNoTracking()
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.CreatedAt)
                .ThenByDescending(n => n.Id)
                .Select(n => new NotificationViewModel
                {
                    Id = n.Id,
                    Message = n.Message,
                    IsRead = n.IsRead,
                    CreatedAt = n.CreatedAt
                })
                .ToListAsync();
        }

        public async Task<int> GetUnreadCountAsync(
            string userId)
        {
            return await dbContext.Notifications
                .AsNoTracking()
                .CountAsync(n =>
                    n.UserId == userId &&
                    !n.IsRead);
        }

        public async Task<bool> MarkAsReadAsync(
            int id, string userId)
        {
            int affectedRows = await dbContext.Notifications
                .Where(n =>
                    n.Id == id &&
                    n.UserId == userId &&
                    !n.IsRead)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(n => n.IsRead, true));

            return affectedRows > 0;
        }

        public async Task<int> MarkAllAsReadAsync(
            string userId)
        {
            return await dbContext.Notifications
                .Where(n =>
                    n.UserId == userId &&
                    !n.IsRead)
                .ExecuteUpdateAsync(setters => setters
                    .SetProperty(n => n.IsRead, true));
        }
    }
}