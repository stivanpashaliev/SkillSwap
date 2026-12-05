
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;
using System.ComponentModel.DataAnnotations;

using SkillSwap.Data;
using SkillSwap.Data.Models.Enums;
using SkillSwap.Services.Implementations;
using SkillSwap.Services.Interfaces;
using SkillSwap.Tests.Helpers;
using SkillSwap.Web.ViewModels.Booking;
using SkillSwap.Web.ViewModels.Notification;

namespace SkillSwap.Tests.Integration
{
    [TestFixture]
    [Category("Integration")]
    [NonParallelizable]
    public class BookingTransactionTests
    {
        private ApplicationDbContext dbContext = null!;
        private BookingService bookingService = null!;
        private CreditService creditService = null!;
        private int skillId;

        private const string OwnerId =
            SqlServerTestDbContextFactory.OwnerId;

        private const string LearnerId =
            SqlServerTestDbContextFactory.LearnerId;

        [SetUp]
        public async Task SetUp()
        {
            dbContext =
                await SqlServerTestDbContextFactory.CreateAsync();

            creditService = new CreditService(dbContext);

            bookingService = new BookingService(
                dbContext,
                creditService,
                new NotificationService(dbContext));

            skillId = await dbContext.Skills
                .Select(s => s.Id)
                .SingleAsync();
        }

        [TearDown]
        public async Task TearDown()
        {
            if (dbContext != null)
            {
                await SqlServerTestDbContextFactory
                    .DeleteAsync(dbContext);
            }
        }

        private BookingFormModel CreateModel(
            DateTime? scheduledAt = null)
        {
            return new BookingFormModel
            {
                SkillId = skillId,
                ScheduledAt = scheduledAt ??
                    DateTime.UtcNow.AddDays(1)
            };
        }

        private ApplicationDbContext CreateIndependentContext()
        {
            string connectionString =
                dbContext.Database.GetConnectionString()!;

            return SqlServerTestDbContextFactory
                .CreateContext(connectionString);
        }

        [Test]
        public async Task CreateBooking_CommitsAllRelatedChanges()
        {
            int bookingId = await bookingService.CreateAsync(
                CreateModel(), LearnerId);

            await using var verificationContext =
                CreateIndependentContext();

            var booking = await verificationContext.Bookings
                .SingleAsync(b => b.Id == bookingId);

            var learner = await verificationContext.Users
                .SingleAsync(u => u.Id == LearnerId);

            var transaction =
                await verificationContext.CreditTransactions
                    .SingleAsync();

            var notification =
                await verificationContext.Notifications
                    .SingleAsync();

            Assert.That(
                booking.Status,
                Is.EqualTo(BookingStatus.Pending));

            Assert.That(learner.CreditBalance, Is.EqualTo(15));

            Assert.That(transaction.Amount, Is.EqualTo(-5));

            Assert.That(
                transaction.Type,
                Is.EqualTo(TransactionType.Spent));

            Assert.That(transaction.BookingId,
                Is.EqualTo(bookingId));

            Assert.That(notification.UserId,
                Is.EqualTo(OwnerId));
        }

        [Test]
        public async Task CreateBooking_NotificationFailure_RollsBackEverything()
        {
            var failingService = new BookingService(
                dbContext,
                creditService,
                new FailingNotificationService());

            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await failingService.CreateAsync(
                    CreateModel(), LearnerId));

            await using var verificationContext =
                CreateIndependentContext();

            Assert.That(
                await verificationContext.Bookings.CountAsync(),
                Is.Zero);

            Assert.That(
                await verificationContext.CreditTransactions
                    .CountAsync(),
                Is.Zero);

            Assert.That(
                await verificationContext.Notifications.CountAsync(),
                Is.Zero);

            var learner = await verificationContext.Users
                .SingleAsync(u => u.Id == LearnerId);

            Assert.That(learner.CreditBalance, Is.EqualTo(20));
        }

        [Test]
        public async Task RejectBooking_CommitsRefundAndStatus()
        {
            int bookingId = await bookingService.CreateAsync(
                CreateModel(), LearnerId);

            bool rejected = await bookingService.RejectAsync(
                bookingId, OwnerId);

            Assert.That(rejected, Is.True);

            await using var verificationContext =
                CreateIndependentContext();

            var booking = await verificationContext.Bookings
                .SingleAsync(b => b.Id == bookingId);

            var transactions =
                await verificationContext.CreditTransactions
                    .Where(t => t.BookingId == bookingId)
                    .ToListAsync();

            Assert.That(
                booking.Status,
                Is.EqualTo(BookingStatus.Rejected));

            Assert.That(transactions.Count, Is.EqualTo(2));

            Assert.That(
                transactions.Sum(t => t.Amount),
                Is.Zero);

            Assert.That(
                await creditService.GetBalanceAsync(LearnerId),
                Is.EqualTo(20));

            Assert.That(
                await verificationContext.Notifications.CountAsync(),
                Is.EqualTo(2));
        }

        [Test]
        public async Task CancelBooking_NotificationFailure_RollsBackRefund()
        {
            int bookingId = await bookingService.CreateAsync(
                CreateModel(), LearnerId);

            var failingService = new BookingService(
                dbContext,
                creditService,
                new FailingNotificationService());

            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await failingService.CancelAsync(
                    bookingId, LearnerId));

            await using var verificationContext =
                CreateIndependentContext();

            var booking = await verificationContext.Bookings
                .SingleAsync(b => b.Id == bookingId);

            var learner = await verificationContext.Users
                .SingleAsync(u => u.Id == LearnerId);

            Assert.That(
                booking.Status,
                Is.EqualTo(BookingStatus.Pending));

            Assert.That(learner.CreditBalance, Is.EqualTo(15));

            Assert.That(
                await verificationContext.CreditTransactions.CountAsync(),
                Is.EqualTo(1));

            Assert.That(
                await verificationContext.Notifications.CountAsync(),
                Is.EqualTo(1));
        }

        [Test]
        public async Task CompleteBooking_CommitsCreditTransfer()
        {
            int bookingId = await bookingService.CreateAsync(
                CreateModel(), LearnerId);

            Assert.That(
                await bookingService.ConfirmAsync(bookingId, OwnerId),
                Is.True);

            var booking =
                await dbContext.Bookings.FindAsync(bookingId);

            booking!.ScheduledAt = DateTime.UtcNow.AddDays(-1);

            await dbContext.SaveChangesAsync();

            Assert.That(
                await bookingService.CompleteAsync(bookingId, OwnerId),
                Is.True);

            await using var verificationContext =
                CreateIndependentContext();

            var completedBooking =
                await verificationContext.Bookings
                    .SingleAsync(b => b.Id == bookingId);

            var owner = await verificationContext.Users
                .SingleAsync(u => u.Id == OwnerId);

            var learner = await verificationContext.Users
                .SingleAsync(u => u.Id == LearnerId);

            var transactions =
                await verificationContext.CreditTransactions
                    .Where(t => t.BookingId == bookingId)
                    .ToListAsync();

            Assert.That(
                completedBooking.Status,
                Is.EqualTo(BookingStatus.Completed));

            Assert.That(owner.CreditBalance, Is.EqualTo(25));
            Assert.That(learner.CreditBalance, Is.EqualTo(15));

            Assert.That(transactions.Count, Is.EqualTo(2));

            Assert.That(
                transactions.Any(t =>
                    t.Type == TransactionType.Earned &&
                    t.Amount == 5 &&
                    t.UserId == OwnerId),
                Is.True);
        }

        [Test]
        public async Task CompleteBooking_NotificationFailure_RollsBackSettlement()
        {
            int bookingId = await bookingService.CreateAsync(
                CreateModel(), LearnerId);

            await bookingService.ConfirmAsync(
                bookingId, OwnerId);

            var booking =
                await dbContext.Bookings.FindAsync(bookingId);

            booking!.ScheduledAt = DateTime.UtcNow.AddDays(-1);

            await dbContext.SaveChangesAsync();

            var failingService = new BookingService(
                dbContext,
                creditService,
                new FailingNotificationService());

            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await failingService.CompleteAsync(
                    bookingId, OwnerId));

            await using var verificationContext =
                CreateIndependentContext();

            var persistedBooking =
                await verificationContext.Bookings
                    .SingleAsync(b => b.Id == bookingId);

            var owner = await verificationContext.Users
                .SingleAsync(u => u.Id == OwnerId);

            Assert.That(
                persistedBooking.Status,
                Is.EqualTo(BookingStatus.Confirmed));

            Assert.That(owner.CreditBalance, Is.EqualTo(20));

            Assert.That(
                await verificationContext.CreditTransactions.CountAsync(),
                Is.EqualTo(1));
        }

        [Test]
        public async Task ConcurrentBookings_CannotOverspendBalance()
        {
            var learner =
                await dbContext.Users.FindAsync(LearnerId);

            learner!.CreditBalance = 5;

            await dbContext.SaveChangesAsync();

            DateTime scheduledAt = DateTime.UtcNow.AddDays(1);

            var firstAttempt =
                TryCreateBookingAsync(scheduledAt);

            var secondAttempt =
                TryCreateBookingAsync(scheduledAt.AddHours(3));

            bool[] results = await Task.WhenAll(
                firstAttempt,
                secondAttempt);

            Assert.That(
                results.Count(result => result),
                Is.EqualTo(1));

            await using var verificationContext =
                CreateIndependentContext();

            var persistedLearner =
                await verificationContext.Users
                    .SingleAsync(u => u.Id == LearnerId);

            Assert.That(
                persistedLearner.CreditBalance,
                Is.Zero);

            Assert.That(
                await verificationContext.Bookings.CountAsync(),
                Is.EqualTo(1));

            Assert.That(
                await verificationContext.CreditTransactions.CountAsync(),
                Is.EqualTo(1));
        }

        [Test]
        public async Task ConcurrentBookings_CannotReserveOverlappingSessions()
        {
            DateTime scheduledAt = DateTime.UtcNow.AddDays(1);

            bool[] results = await Task.WhenAll(
                TryCreateBookingAsync(scheduledAt),
                TryCreateBookingAsync(scheduledAt.AddMinutes(30)));

            Assert.That(
                results.Count(result => result),
                Is.EqualTo(1));

            await using var verificationContext =
                CreateIndependentContext();

            Assert.That(
                await verificationContext.Bookings.CountAsync(),
                Is.EqualTo(1));

            Assert.That(
                await verificationContext.CreditTransactions.CountAsync(),
                Is.EqualTo(1));

            var learner = await verificationContext.Users
                .SingleAsync(u => u.Id == LearnerId);

            Assert.That(
                learner.CreditBalance,
                Is.EqualTo(15));
        }

        private async Task<bool> TryCreateBookingAsync(
            DateTime scheduledAt)
        {
            await using var context =
                CreateIndependentContext();

            var service = new BookingService(
                context,
                new CreditService(context),
                new NotificationService(context));

            try
            {
                await service.CreateAsync(
                    CreateModel(scheduledAt),
                    LearnerId);

                return true;
            }
            catch (ValidationException)
            {
                return false;
            }
            catch (Exception exception)
                when (IsSqlServerDeadlock(exception))
            {
                return false;
            }
        }

        private static bool IsSqlServerDeadlock(
            Exception exception)
        {
            Exception? current = exception;

            while (current != null)
            {
                if (current is SqlException sqlException &&
                    sqlException.Number == 1205)
                {
                    return true;
                }

                current = current.InnerException;
            }

            return false;
        }

        private sealed class FailingNotificationService
            : INotificationService
        {
            public Task CreateAsync(
                string userId, string message)
            {
                throw new InvalidOperationException(
                    "Simulated notification failure.");
            }

            public Task<IEnumerable<NotificationViewModel>>
                GetMyNotificationsAsync(string userId)
            {
                throw new NotSupportedException();
            }

            public Task<int> GetUnreadCountAsync(string userId)
            {
                throw new NotSupportedException();
            }

            public Task<bool> MarkAsReadAsync(
                int id, string userId)
            {
                throw new NotSupportedException();
            }

            public Task<int> MarkAllAsReadAsync(string userId)
            {
                throw new NotSupportedException();
            }
        }
    }
}
