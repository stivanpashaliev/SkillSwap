using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;
using System.Linq.Expressions;

using SkillSwap.Data;
using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;
using SkillSwap.Services.Interfaces;
using SkillSwap.Web.ViewModels.Booking;

namespace SkillSwap.Services.Implementations
{
    public class BookingService : IBookingService
    {
        private readonly ApplicationDbContext dbContext;

        public BookingService(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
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
                DurationMinutes = b.Skill.DurationMinutes
            };

        public async Task<int> CreateAsync(
            BookingFormModel model, string userId)
        {
            Validator.ValidateObject(
                model,
                new ValidationContext(model),
                validateAllProperties: true);

            DateTime scheduledAt = model.ScheduledAt.Kind
                == DateTimeKind.Local
                ? model.ScheduledAt.ToUniversalTime()
                : DateTime.SpecifyKind(
                    model.ScheduledAt, DateTimeKind.Utc);

            if (scheduledAt <= DateTime.UtcNow)
            {
                throw new ValidationException(
                    "The scheduled date must be in the future.");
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

            ApplicationUser? learner = await dbContext.Users
                .AsNoTracking()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (learner == null)
            {
                throw new InvalidOperationException(
                    "The specified user does not exist.");
            }

            if (learner.CreditBalance < skill.CreditCost)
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
                CreditCost = skill.CreditCost
            };

            await dbContext.Bookings.AddAsync(booking);
            await dbContext.SaveChangesAsync();

            return booking.Id;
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

        public async Task<bool> ConfirmAsync(
            int id, string userId)
        {
            Booking? booking = await dbContext.Bookings
                .Include(b => b.Skill)
                .Include(b => b.Learner)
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

            if (booking.Learner.CreditBalance <
                booking.CreditCost)
            {
                return false;
            }

            bool hasConflict = await HasConflictAsync(
                booking.LearnerId,
                booking.Skill.OwnerId,
                booking.ScheduledAt,
                booking.Skill.DurationMinutes,
                booking.Id);

            if (hasConflict)
            {
                return false;
            }

            booking.Status = BookingStatus.Confirmed;

            await dbContext.SaveChangesAsync();

            return true;
        }

        public async Task<bool> RejectAsync(
            int id, string userId)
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

            booking.Status = BookingStatus.Rejected;

            await dbContext.SaveChangesAsync();

            return true;
        }

        public async Task<bool> CancelAsync(
            int id, string userId)
        {
            Booking? booking = await dbContext.Bookings
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    (b.LearnerId == userId ||
                     b.Skill.OwnerId == userId) &&
                    (b.Status == BookingStatus.Pending ||
                     b.Status == BookingStatus.Confirmed));

            if (booking == null ||
                booking.ScheduledAt <= DateTime.UtcNow)
            {
                return false;
            }

            booking.Status = BookingStatus.Cancelled;

            await dbContext.SaveChangesAsync();

            return true;
        }

        public async Task<bool> CompleteAsync(
            int id, string userId)
        {
            Booking? booking = await dbContext.Bookings
                .Include(b => b.Skill)
                .FirstOrDefaultAsync(b =>
                    b.Id == id &&
                    b.Skill.OwnerId == userId &&
                    b.Status == BookingStatus.Confirmed);

            if (booking == null)
            {
                return false;
            }

            DateTime endTime = booking.ScheduledAt
                .AddMinutes(booking.Skill.DurationMinutes);

            if (endTime > DateTime.UtcNow)
            {
                return false;
            }

            booking.Status = BookingStatus.Completed;

            await dbContext.SaveChangesAsync();

            return true;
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
                        b.Skill.DurationMinutes) > scheduledAt);
        }
    }
}