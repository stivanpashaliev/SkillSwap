using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Linq.Expressions;

using SkillSwap.Data;
using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;
using SkillSwap.Services.Interfaces;
using SkillSwap.Web.ViewModels.Review;

namespace SkillSwap.Services.Implementations
{
    public class ReviewService : IReviewService
    {
        private readonly ApplicationDbContext dbContext;

        public ReviewService(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        private static readonly Expression<Func<Review, ReviewViewModel>>
            ReviewProjection = r => new ReviewViewModel
            {
                Id = r.Id,
                BookingId = r.BookingId,
                SkillId = r.Booking.SkillId,
                SkillTitle = r.Booking.Skill.Title,
                ReviewerId = r.Booking.LearnerId,
                ReviewerName = r.Booking.Learner.FullName,
                Rating = r.Rating,
                Comment = r.Comment,
                CreatedAt = r.CreatedAt
            };

        public async Task<int> CreateAsync(
            ReviewFormModel model, string userId)
        {
            model.Comment = string.IsNullOrWhiteSpace(model.Comment)
                ? null
                : model.Comment.Trim();

            Validator.ValidateObject(
                model,
                new ValidationContext(model),
                validateAllProperties: true);

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                bool canReview = await CanReviewAsync(
                    model.BookingId, userId);

                if (!canReview)
                {
                    throw new ValidationException(
                        "You cannot review this booking.");
                }

                Review review = new Review
                {
                    BookingId = model.BookingId,
                    Rating = model.Rating,
                    Comment = model.Comment,
                    CreatedAt = DateTime.UtcNow
                };

                dbContext.Reviews.Add(review);

                await dbContext.SaveChangesAsync();

                await transaction.CommitAsync();

                return review.Id;
            }
            catch
            {
                await transaction.RollbackAsync();

                dbContext.ChangeTracker.Clear();

                throw;
            }
        }

        public async Task<bool> CanReviewAsync(
            int bookingId, string userId)
        {
            return await dbContext.Bookings
                .AsNoTracking()
                .AnyAsync(b =>
                    b.Id == bookingId &&
                    b.LearnerId == userId &&
                    b.Status == BookingStatus.Completed &&
                    b.Review == null);
        }

        public async Task<bool> ExistsAsync(int bookingId)
        {
            return await dbContext.Reviews
                .AsNoTracking()
                .AnyAsync(r => r.BookingId == bookingId);
        }

        public async Task<IEnumerable<ReviewViewModel>>
            GetBySkillIdAsync(int skillId)
        {
            return await dbContext.Reviews
                .AsNoTracking()
                .Where(r => r.Booking.SkillId == skillId)
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.Id)
                .Select(ReviewProjection)
                .ToListAsync();
        }

        public async Task<IEnumerable<ReviewViewModel>>
            GetByOwnerIdAsync(string ownerId)
        {
            return await dbContext.Reviews
                .AsNoTracking()
                .Where(r => r.Booking.Skill.OwnerId == ownerId)
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.Id)
                .Select(ReviewProjection)
                .ToListAsync();
        }

        public async Task<IEnumerable<ReviewViewModel>>
            GetMyReviewsAsync(string userId)
        {
            return await dbContext.Reviews
                .AsNoTracking()
                .Where(r => r.Booking.LearnerId == userId)
                .OrderByDescending(r => r.CreatedAt)
                .ThenByDescending(r => r.Id)
                .Select(ReviewProjection)
                .ToListAsync();
        }

        public async Task<ReviewSummaryViewModel>
            GetSkillSummaryAsync(int skillId)
        {
            IQueryable<Review> query = dbContext.Reviews
                .AsNoTracking()
                .Where(r => r.Booking.SkillId == skillId);

            return await GetSummaryAsync(query);
        }

        public async Task<ReviewSummaryViewModel>
            GetOwnerSummaryAsync(string ownerId)
        {
            IQueryable<Review> query = dbContext.Reviews
                .AsNoTracking()
                .Where(r => r.Booking.Skill.OwnerId == ownerId);

            return await GetSummaryAsync(query);
        }

        private async Task<ReviewSummaryViewModel>
            GetSummaryAsync(IQueryable<Review> query)
        {
            ReviewSummaryViewModel? summary = await query
                .GroupBy(r => 1)
                .Select(g => new ReviewSummaryViewModel
                {
                    AverageRating = g.Average(r => r.Rating),
                    TotalReviews = g.Count()
                })
                .FirstOrDefaultAsync();

            summary ??= new ReviewSummaryViewModel();

            summary.AverageRating = Math.Round(
                summary.AverageRating, 1);

            return summary;
        }
    }
}