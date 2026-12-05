
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

using SkillSwap.Data;
using SkillSwap.Data.Models.Enums;
using SkillSwap.Services.Implementations;
using SkillSwap.Tests.Helpers;
using SkillSwap.Web.ViewModels.Booking;

namespace SkillSwap.Tests.Services
{
    [TestFixture]
    public class BookingServiceTests
    {
        private ApplicationDbContext dbContext = null!;
        private BookingService service = null!;
        private CreditService creditService = null!;
        private NotificationService notificationService = null!;

        private const string OwnerId =
            TestDbContextFactory.OwnerId;

        private const string LearnerId =
            TestDbContextFactory.LearnerId;

        [SetUp]
        public async Task SetUp()
        {
            dbContext = await TestDbContextFactory.CreateAsync();

            creditService = new CreditService(dbContext);

            notificationService =
                new NotificationService(dbContext);

            service = new BookingService(
                dbContext,
                creditService,
                notificationService);
        }

        [TearDown]
        public async Task TearDown()
        {
            await dbContext.DisposeAsync();
        }

        private BookingFormModel CreateModel(
            int skillId = 1,
            DateTime? scheduledAt = null)
        {
            return new BookingFormModel
            {
                SkillId = skillId,
                ScheduledAt = scheduledAt ??
                    DateTime.UtcNow.AddDays(1)
            };
        }

        private async Task<int> CreateBookingAsync()
        {
            return await service.CreateAsync(
                CreateModel(), LearnerId);
        }

        private async Task<BookingStatus> GetStatusAsync(int id)
        {
            return await dbContext.Bookings
                .AsNoTracking()
                .Where(b => b.Id == id)
                .Select(b => b.Status)
                .SingleAsync();
        }

        private async Task MoveBookingToPastAsync(int id)
        {
            var booking = await dbContext.Bookings.FindAsync(id);

            booking!.ScheduledAt = DateTime.UtcNow.AddDays(-1);

            await dbContext.SaveChangesAsync();
        }

        [Test]
        public async Task CreateAsync_ValidBooking_CreatesPendingBooking()
        {
            var id = await CreateBookingAsync();

            var booking = await dbContext.Bookings.FindAsync(id);

            Assert.That(booking, Is.Not.Null);
            Assert.That(booking!.Status,
                Is.EqualTo(BookingStatus.Pending));
            Assert.That(booking.LearnerId, Is.EqualTo(LearnerId));
            Assert.That(booking.SkillId, Is.EqualTo(1));
            Assert.That(booking.CreditCost, Is.EqualTo(5));
            Assert.That(booking.DurationMinutes, Is.EqualTo(60));

            Assert.That(
                await creditService.GetBalanceAsync(LearnerId),
                Is.EqualTo(15));
        }

        [Test]
        public async Task CreateAsync_CreatesOwnerNotification()
        {
            await CreateBookingAsync();

            var notification = await dbContext.Notifications
                .SingleAsync();

            Assert.That(notification.UserId, Is.EqualTo(OwnerId));
            Assert.That(notification.IsRead, Is.False);
        }

        [Test]
        public void CreateAsync_OwnSkill_ThrowsException()
        {
            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    CreateModel(), OwnerId));
        }

        [TestCase(3)]
        [TestCase(999)]
        public void CreateAsync_UnavailableSkill_ThrowsException(
            int skillId)
        {
            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    CreateModel(skillId), LearnerId));
        }

        [Test]
        public void CreateAsync_PastDate_ThrowsException()
        {
            var model = CreateModel(
                scheduledAt: DateTime.UtcNow.AddDays(-1));

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    model, LearnerId));
        }

        [Test]
        public void CreateAsync_DateTooFarAhead_ThrowsException()
        {
            var model = CreateModel(
                scheduledAt: DateTime.UtcNow.AddYears(2));

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    model, LearnerId));
        }

        [Test]
        public async Task CreateAsync_InsufficientCredits_ThrowsException()
        {
            var learner = await dbContext.Users.FindAsync(LearnerId);

            learner!.CreditBalance = 2;

            await dbContext.SaveChangesAsync();

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    CreateModel(), LearnerId));

            Assert.That(
                await dbContext.Bookings.CountAsync(),
                Is.Zero);

            Assert.That(
                await dbContext.CreditTransactions.CountAsync(),
                Is.Zero);

            Assert.That(
                await creditService.GetBalanceAsync(LearnerId),
                Is.EqualTo(2));
        }

        [Test]
        public async Task CreateAsync_OverlappingBooking_ThrowsException()
        {
            var scheduledAt = DateTime.UtcNow.AddDays(1);

            await service.CreateAsync(
                CreateModel(1, scheduledAt),
                LearnerId);

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    CreateModel(1, scheduledAt.AddMinutes(30)),
                    LearnerId));

            Assert.That(
                await dbContext.Bookings.CountAsync(),
                Is.EqualTo(1));

            Assert.That(
                await creditService.GetBalanceAsync(LearnerId),
                Is.EqualTo(15));
        }

        [Test]
        public async Task CreateAsync_NonOverlappingBookings_Succeeds()
        {
            var scheduledAt = DateTime.UtcNow.AddDays(1);

            await service.CreateAsync(
                CreateModel(1, scheduledAt),
                LearnerId);

            await service.CreateAsync(
                CreateModel(1, scheduledAt.AddHours(2)),
                LearnerId);

            Assert.That(
                await dbContext.Bookings.CountAsync(),
                Is.EqualTo(2));

            Assert.That(
                await creditService.GetBalanceAsync(LearnerId),
                Is.EqualTo(10));
        }

        [Test]
        public async Task GetMyBookingsAsync_ReturnsLearnerBookings()
        {
            var id = await CreateBookingAsync();

            var result = await service.GetMyBookingsAsync(LearnerId);

            Assert.That(result.Count(), Is.EqualTo(1));
            Assert.That(result.Single().Id, Is.EqualTo(id));

            var ownerBookings =
                await service.GetMyBookingsAsync(OwnerId);

            Assert.That(ownerBookings, Is.Empty);
        }

        [Test]
        public async Task GetReceivedBookingsAsync_ReturnsOwnerBookings()
        {
            var id = await CreateBookingAsync();

            var result =
                await service.GetReceivedBookingsAsync(OwnerId);

            Assert.That(result.Count(), Is.EqualTo(1));
            Assert.That(result.Single().Id, Is.EqualTo(id));

            var learnerBookings =
                await service.GetReceivedBookingsAsync(LearnerId);

            Assert.That(learnerBookings, Is.Empty);
        }

        [Test]
        public async Task GetByIdAsync_Participants_CanAccessBooking()
        {
            var id = await CreateBookingAsync();

            Assert.That(
                await service.GetByIdAsync(id, OwnerId),
                Is.Not.Null);

            Assert.That(
                await service.GetByIdAsync(id, LearnerId),
                Is.Not.Null);
        }

        [Test]
        public async Task GetByIdAsync_UnauthorizedUser_ReturnsNull()
        {
            var id = await CreateBookingAsync();

            var result =
                await service.GetByIdAsync(id, "unknown-user");

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task GetByIdAsync_MissingBooking_ReturnsNull()
        {
            var result =
                await service.GetByIdAsync(999, LearnerId);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task ConfirmAsync_Owner_ConfirmsBooking()
        {
            var id = await CreateBookingAsync();

            var result = await service.ConfirmAsync(id, OwnerId);

            Assert.That(result, Is.True);

            Assert.That(
                await GetStatusAsync(id),
                Is.EqualTo(BookingStatus.Confirmed));

            Assert.That(
                await creditService.GetBalanceAsync(LearnerId),
                Is.EqualTo(15));

            Assert.That(
                await creditService.GetBalanceAsync(OwnerId),
                Is.EqualTo(20));
        }

        [Test]
        public async Task ConfirmAsync_Learner_ReturnsFalse()
        {
            var id = await CreateBookingAsync();

            var result = await service.ConfirmAsync(id, LearnerId);

            Assert.That(result, Is.False);

            Assert.That(
                await GetStatusAsync(id),
                Is.EqualTo(BookingStatus.Pending));
        }

        [Test]
        public async Task ConfirmAsync_PastBooking_ReturnsFalse()
        {
            var id = await CreateBookingAsync();

            await MoveBookingToPastAsync(id);

            Assert.That(
                await service.ConfirmAsync(id, OwnerId),
                Is.False);
        }

        [Test]
        public async Task ConfirmAsync_InactiveSkill_ReturnsFalse()
        {
            var id = await CreateBookingAsync();

            var skill = await dbContext.Skills.FindAsync(1);

            skill!.IsActive = false;

            await dbContext.SaveChangesAsync();

            Assert.That(
                await service.ConfirmAsync(id, OwnerId),
                Is.False);
        }

        [Test]
        public async Task ConfirmAsync_AlreadyConfirmed_ReturnsFalse()
        {
            var id = await CreateBookingAsync();

            await service.ConfirmAsync(id, OwnerId);

            Assert.That(
                await service.ConfirmAsync(id, OwnerId),
                Is.False);
        }

        [Test]
        public async Task RejectAsync_Owner_RefundsCredits()
        {
            var id = await CreateBookingAsync();

            var result = await service.RejectAsync(id, OwnerId);

            Assert.That(result, Is.True);

            Assert.That(
                await GetStatusAsync(id),
                Is.EqualTo(BookingStatus.Rejected));

            Assert.That(
                await creditService.GetBalanceAsync(LearnerId),
                Is.EqualTo(20));
        }

        [Test]
        public async Task RejectAsync_Learner_ReturnsFalse()
        {
            var id = await CreateBookingAsync();

            Assert.That(
                await service.RejectAsync(id, LearnerId),
                Is.False);

            Assert.That(
                await GetStatusAsync(id),
                Is.EqualTo(BookingStatus.Pending));
        }

        [Test]
        public async Task RejectAsync_ConfirmedBooking_ReturnsFalse()
        {
            var id = await CreateBookingAsync();

            await service.ConfirmAsync(id, OwnerId);

            Assert.That(
                await service.RejectAsync(id, OwnerId),
                Is.False);
        }

        [TestCase(LearnerId)]
        [TestCase(OwnerId)]
        public async Task CancelAsync_Participant_RefundsCredits(
            string userId)
        {
            var id = await CreateBookingAsync();

            var result = await service.CancelAsync(id, userId);

            Assert.That(result, Is.True);

            Assert.That(
                await GetStatusAsync(id),
                Is.EqualTo(BookingStatus.Cancelled));

            Assert.That(
                await creditService.GetBalanceAsync(LearnerId),
                Is.EqualTo(20));
        }

        [Test]
        public async Task CancelAsync_ConfirmedBooking_RefundsCredits()
        {
            var id = await CreateBookingAsync();

            await service.ConfirmAsync(id, OwnerId);

            Assert.That(
                await service.CancelAsync(id, LearnerId),
                Is.True);

            Assert.That(
                await GetStatusAsync(id),
                Is.EqualTo(BookingStatus.Cancelled));

            Assert.That(
                await creditService.GetBalanceAsync(LearnerId),
                Is.EqualTo(20));
        }

        [Test]
        public async Task CancelAsync_UnauthorizedUser_ReturnsFalse()
        {
            var id = await CreateBookingAsync();

            Assert.That(
                await service.CancelAsync(id, "unknown-user"),
                Is.False);
        }

        [Test]
        public async Task CancelAsync_StartedConfirmedBooking_ReturnsFalse()
        {
            var id = await CreateBookingAsync();

            await service.ConfirmAsync(id, OwnerId);
            await MoveBookingToPastAsync(id);

            Assert.That(
                await service.CancelAsync(id, LearnerId),
                Is.False);
        }

        [Test]
        public async Task CancelAsync_AlreadyCancelled_ReturnsFalse()
        {
            var id = await CreateBookingAsync();

            await service.CancelAsync(id, LearnerId);

            Assert.That(
                await service.CancelAsync(id, LearnerId),
                Is.False);

            Assert.That(
                await creditService.GetBalanceAsync(LearnerId),
                Is.EqualTo(20));

            Assert.That(
                await dbContext.CreditTransactions.CountAsync(),
                Is.EqualTo(2));
        }

        [Test]
        public async Task CompleteAsync_FinishedBooking_TransfersCredits()
        {
            var id = await CreateBookingAsync();

            await service.ConfirmAsync(id, OwnerId);
            await MoveBookingToPastAsync(id);

            var result = await service.CompleteAsync(id, OwnerId);

            Assert.That(result, Is.True);

            Assert.That(
                await GetStatusAsync(id),
                Is.EqualTo(BookingStatus.Completed));

            Assert.That(
                await creditService.GetBalanceAsync(OwnerId),
                Is.EqualTo(25));

            Assert.That(
                await creditService.GetBalanceAsync(LearnerId),
                Is.EqualTo(15));
        }

        [Test]
        public async Task CompleteAsync_FutureBooking_ReturnsFalse()
        {
            var id = await CreateBookingAsync();

            await service.ConfirmAsync(id, OwnerId);

            Assert.That(
                await service.CompleteAsync(id, OwnerId),
                Is.False);
        }

        [Test]
        public async Task CompleteAsync_PendingBooking_ReturnsFalse()
        {
            var id = await CreateBookingAsync();

            await MoveBookingToPastAsync(id);

            Assert.That(
                await service.CompleteAsync(id, OwnerId),
                Is.False);
        }

        [Test]
        public async Task CompleteAsync_Learner_ReturnsFalse()
        {
            var id = await CreateBookingAsync();

            await service.ConfirmAsync(id, OwnerId);
            await MoveBookingToPastAsync(id);

            Assert.That(
                await service.CompleteAsync(id, LearnerId),
                Is.False);
        }

        [Test]
        public async Task CompleteAsync_AlreadyCompleted_ReturnsFalse()
        {
            var id = await CreateBookingAsync();

            await service.ConfirmAsync(id, OwnerId);
            await MoveBookingToPastAsync(id);
            await service.CompleteAsync(id, OwnerId);

            Assert.That(
                await service.CompleteAsync(id, OwnerId),
                Is.False);

            Assert.That(
                await creditService.GetBalanceAsync(OwnerId),
                Is.EqualTo(25));

            Assert.That(
                await dbContext.CreditTransactions.CountAsync(),
                Is.EqualTo(2));
        }

        [Test]
        public async Task Booking_PreservesOriginalCostAndDuration()
        {
            var id = await CreateBookingAsync();

            var skill = await dbContext.Skills.FindAsync(1);

            skill!.CreditCost = 10;
            skill.DurationMinutes = 120;

            await dbContext.SaveChangesAsync();

            var booking = await service.GetByIdAsync(id, LearnerId);

            Assert.That(booking, Is.Not.Null);
            Assert.That(booking!.CreditCost, Is.EqualTo(5));
            Assert.That(booking.DurationMinutes, Is.EqualTo(60));

            await service.ConfirmAsync(id, OwnerId);
            await MoveBookingToPastAsync(id);
            await service.CompleteAsync(id, OwnerId);

            Assert.That(
                await creditService.GetBalanceAsync(OwnerId),
                Is.EqualTo(25));
        }
    }
}
