
using Microsoft.EntityFrameworkCore;

using SkillSwap.Data;
using SkillSwap.Data.Models.Enums;
using SkillSwap.Services.Interfaces;
using SkillSwap.Web.ViewModels.Admin;

namespace SkillSwap.Services.Implementations
{
    public class AdminService : IAdminService
    {
        private readonly ApplicationDbContext dbContext;

        public AdminService(
            ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<DashboardViewModel> GetDashboardAsync()
        {
            int totalUsers = await dbContext.Users
                .CountAsync();

            var skillCounts = await dbContext.Skills
                .AsNoTracking()
                .GroupBy(s => s.IsActive)
                .Select(g => new
                {
                    IsActive = g.Key,
                    Count = g.Count()
                })
                .ToDictionaryAsync(
                    g => g.IsActive,
                    g => g.Count);

            var bookingCounts = await dbContext.Bookings
                .AsNoTracking()
                .GroupBy(b => b.Status)
                .Select(g => new
                {
                    Status = g.Key,
                    Count = g.Count()
                })
                .ToDictionaryAsync(
                    g => g.Status,
                    g => g.Count);

            int totalCategories = await dbContext.Categories
                .CountAsync();

            int totalReviews = await dbContext.Reviews
                .CountAsync();

            long totalCredits = await dbContext.Users
                .SumAsync(u => (long)u.CreditBalance);

            return new DashboardViewModel
            {
                TotalUsers = totalUsers,

                TotalSkills = skillCounts.Values.Sum(),

                ActiveSkills = skillCounts
                    .GetValueOrDefault(true),

                InactiveSkills = skillCounts
                    .GetValueOrDefault(false),

                TotalCategories = totalCategories,

                TotalBookings = bookingCounts.Values.Sum(),

                PendingBookings = bookingCounts
                    .GetValueOrDefault(BookingStatus.Pending),

                ConfirmedBookings = bookingCounts
                    .GetValueOrDefault(BookingStatus.Confirmed),

                CompletedBookings = bookingCounts
                    .GetValueOrDefault(BookingStatus.Completed),

                CancelledBookings = bookingCounts
                    .GetValueOrDefault(BookingStatus.Cancelled),

                RejectedBookings = bookingCounts
                    .GetValueOrDefault(BookingStatus.Rejected),

                TotalReviews = totalReviews,

                TotalCredits = totalCredits
            };
        }
    }
}
