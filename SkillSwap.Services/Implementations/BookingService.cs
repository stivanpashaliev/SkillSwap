using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Data;
using System.Linq.Expressions;

using SkillSwap.Data;
using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;
using SkillSwap.Services.Interfaces;
using SkillSwap.Web.ViewModels.Booking;
using static SkillSwap.Common.EntityValidationConstants.Booking;

namespace SkillSwap.Services.Implementations
{
    public class BookingService : IBookingService
    {
        private readonly ApplicationDbContext dbContext;
        private readonly ICreditService creditService;
        private readonly INotificationService notificationService;

        public BookingService(
                ApplicationDbContext dbContext,
                ICreditService creditService,
                INotificationService notificationService)
        {
            this.dbContext = dbContext;
            this.creditService = creditService;
            this.notificationService = notificationService;
        }

        private static readonly Expression<Func<Booking, BookingViewModel>>
            BookingProjection = b => new BookingViewModel
            {
                Id = b.Id,
                SkillId = b.SkillId,
                SkillTitle = b.Skill.Title,
                OwnerId = b.Skill.OwnerId,
                OwnerName = b.Skill.Owner.FullName,
                LearnerId = b.LearnerId,
                LearnerName = b.Learner.FullName,
                ScheduledAt = b.ScheduledAt,
                CreatedAt = b.CreatedAt,
                Status = b.Status.ToString(),
                CreditCost = b.CreditCost,
                DurationMinutes = b.DurationMinutes
            };

        public Task<int> CreateAsync(
            BookingFormModel model, string userId)
        {
            return ExecuteInTransactionAsync(async () =>
            {
                Validator.ValidateObject(
                    model,
                    new ValidationContext(model),
                    validateAllProperties: true);

                DateTime scheduledAt =
                    model.ScheduledAt.Kind == DateTimeKind.Local
                        ? model.ScheduledAt.ToUniversalTime()
                        : DateTime.SpecifyKind(
                            model.ScheduledAt, DateTimeKind.Utc);

                DateTime now = DateTime.UtcNow;

                if (scheduledAt <= now)
                {
                    throw new ValidationException(
                        "The scheduled date must be in the future.");
                }

                if (scheduledAt > now.AddYears(MaxBookingYearsAhead))
                {
                    throw new ValidationException(
                        "Bookings must be scheduled within one year.");
                }

                Skill? skill = await dbContext.Skills
                    .AsNoTracking()
                    .FirstOrDefaultAsync(s =>
                        s.Id == model.SkillId && s.IsActive);

                if (skill == null)
                {
                    throw new ValidationException(
                        "The selected skill does not exist.");
                }

                if (skill.OwnerId == userId)
                {
                    throw new ValidationException(
                        "You cannot book your own skill.");
                }

                int balance = await creditService
                    .GetBalanceAsync(userId);

                if (balance < skill.CreditCost)
                {
                    throw new ValidationException(
                        "You do not have enough credits.");
                }

                bool hasConflict = await HasConflictAsync(
                    userId,
                    skill.OwnerId,
                    scheduledAt,
                    skill.DurationMinutes);

                if (hasConflict)
                {
                    throw new ValidationException(
                        "The selected time overlaps with another booking.");
                }

                Booking booking = new Booking
                {
                    SkillId = skill.Id,
                    LearnerId = userId,
                    ScheduledAt = scheduledAt,
                    CreatedAt = DateTime.UtcNow,
                    Status = BookingStatus.Pending,
                    CreditCost = skill.CreditCost,
                    DurationMinutes = skill.DurationMinutes
                };

                dbContext.Bookings.Add(booking);

                await dbContext.SaveChangesAsync();

                await creditService.ReserveAsync(booking);

                await notificationService.CreateAsync(
                      skill.OwnerId,
                      $"You have received a new booking request for '{skill.Title}'.");

                return booking.Id;
            });
        }

        public async Task<IEnumerable<BookingViewModel>>
            GetMyBookingsAsync(string userId)
        {
            return await dbContext.Bookings
                .AsNoTracking()
                .Where(b => b.LearnerId == userId)
                .OrderByDescending(b => b.ScheduledAt)
                .ThenByDescending(b => b.Id)
                .Select(BookingProjection)
                .ToListAsync();
        }

        public async Task<IEnumerable<BookingViewModel>>
            GetReceivedBookingsAsync(string userId)
        {
            return await dbContext.Bookings
                .AsNoTracking()
                .Where(b => b.Skill.OwnerId == userId)
                .OrderByDescending(b => b.ScheduledAt)
                .ThenByDescending(b => b.Id)
                .Select(BookingProjection)
                .ToListAsync();
        }

        public async Task<BookingViewModel?> GetByIdAsync(
            int id, string userId)
        {
            return await dbContext.Bookings
                .AsNoTracking()
                .Where(b =>
                    b.Id == id &&
                    (b.LearnerId == userId ||
                     b.Skill.OwnerId == userId))
                .Select(BookingProjection)
                .FirstOrDefaultAsync();
        }

        public Task<bool> ConfirmAsync(
            int id, string userId)
        {
            return ExecuteInTransactionAsync(async () =>
            {
                Booking? booking = await dbContext.Bookings
                    .Include(b => b.Skill)
                    .FirstOrDefaultAsync(b =>
                        b.Id == id &&
                        b.Skill.OwnerId == userId &&
                        b.Status == BookingStatus.Pending);

                if (booking == null)
                {
                    return false;
                }

                if (!booking.Skill.IsActive ||
                    booking.ScheduledAt <= DateTime.UtcNow)
                {
                    return false;
                }

                bool hasReservation =
                    await dbContext.CreditTransactions
                        .AnyAsync(t =>
                            t.BookingId == booking.Id &&
                            t.UserId == booking.LearnerId &&
                            t.Type == TransactionType.Spent &&
                            t.Amount == -booking.CreditCost);

                if (!hasReservation)
                {
                    return false;
                }

                bool hasConflict = await HasConflictAsync(
                    booking.LearnerId,
                    booking.Skill.OwnerId,
                    booking.ScheduledAt,
                    booking.DurationMinutes,
                    booking.Id);

                if (hasConflict)
                {
                    return false;
                }

                booking.Status = BookingStatus.Confirmed;

                await dbContext.SaveChangesAsync();

                await notificationService.CreateAsync(
                    booking.LearnerId,
                    $"Your booking for '{booking.Skill.Title}' has been confirmed.");

                return true;
            });
        }

        public Task<bool> RejectAsync(
            int id, string userId)
        {
            return ExecuteInTransactionAsync(async () =>
            {
                Booking? booking = await dbContext.Bookings
                    .FirstOrDefaultAsync(b =>
                        b.Id == id &&
                        b.Skill.OwnerId == userId &&
                        b.Status == BookingStatus.Pending);

                if (booking == null)
                {
                    return false;
                }

                await creditService.RefundAsync(booking);

                booking.Status = BookingStatus.Rejected;

                await dbContext.SaveChangesAsync();

                await notificationService.CreateAsync(
                    booking.LearnerId,
                    "Your booking request has been rejected. Your credits have been refunded.");

                return true;
            });
        }

        public Task<bool> CancelAsync(
            int id, string userId)
        {
            return ExecuteInTransactionAsync(async () =>
            {
                Booking? booking = await dbContext.Bookings
                    .Include(b => b.Skill)
                    .FirstOrDefaultAsync(b =>
                        b.Id == id &&
                        (b.LearnerId == userId ||
                         b.Skill.OwnerId == userId) &&
                        (b.Status == BookingStatus.Pending ||
                         b.Status == BookingStatus.Confirmed));

                if (booking == null)
                {
                    return false;
                }

                if (booking.Status == BookingStatus.Confirmed &&
                    booking.ScheduledAt <= DateTime.UtcNow)
                {
                    return false;
                }

                await creditService.RefundAsync(booking);

                booking.Status = BookingStatus.Cancelled;

                string recipientId = booking.LearnerId == userId
                    ? booking.Skill.OwnerId
                    : booking.LearnerId;

                await notificationService.CreateAsync(
                    recipientId,
                    $"The booking for '{booking.Skill.Title}' has been cancelled.");


                await dbContext.SaveChangesAsync();

                return true;
            });
        }

        public Task<bool> CompleteAsync(
            int id, string userId)
        {
            return ExecuteInTransactionAsync(async () =>
            {
                Booking? booking = await dbContext.Bookings
                    .FirstOrDefaultAsync(b =>
                        b.Id == id &&
                        b.Skill.OwnerId == userId &&
                        b.Status == BookingStatus.Confirmed);

                if (booking == null)
                {
                    return false;
                }

                DateTime endTime = booking.ScheduledAt
                    .AddMinutes(booking.DurationMinutes);

                if (endTime > DateTime.UtcNow)
                {
                    return false;
                }

                await creditService.ReleaseAsync(booking);

                booking.Status = BookingStatus.Completed;

                await dbContext.SaveChangesAsync();

                await notificationService.CreateAsync(
                    booking.LearnerId,
                    "Your training session has been completed. You can now leave a review.");

                await notificationService.CreateAsync(
                    userId,
                    $"You have earned {booking.CreditCost} credits for completing a training session.");

                return true;
            });
        }

        private async Task<bool> HasConflictAsync(
            string learnerId,
            string ownerId,
            DateTime scheduledAt,
            int durationMinutes,
            int? excludedBookingId = null)
        {
            DateTime endTime =
                scheduledAt.AddMinutes(durationMinutes);

            return await dbContext.Bookings
                .AsNoTracking()
                .AnyAsync(b =>
                    (!excludedBookingId.HasValue ||
                     b.Id != excludedBookingId.Value) &&

                    (b.Status == BookingStatus.Pending ||
                     b.Status == BookingStatus.Confirmed) &&

                    (b.LearnerId == learnerId ||
                     b.LearnerId == ownerId ||
                     b.Skill.OwnerId == learnerId ||
                     b.Skill.OwnerId == ownerId) &&

                    b.ScheduledAt < endTime &&

                    b.ScheduledAt.AddMinutes(
                        b.DurationMinutes) > scheduledAt);
        }

        private async Task<T> ExecuteInTransactionAsync<T>(
            Func<Task<T>> operation)
        {
            await using var transaction =
                await dbContext.Database.BeginTransactionAsync(
                    IsolationLevel.Serializable);

            try
            {
                T result = await operation();

                await transaction.CommitAsync();

                return result;
            }
            catch
            {
                await transaction.RollbackAsync();

                dbContext.ChangeTracker.Clear();

                throw;
            }
        }
    }
}