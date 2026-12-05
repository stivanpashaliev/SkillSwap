
using Microsoft.EntityFrameworkCore;

using SkillSwap.Data;
using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;
using SkillSwap.Services.Implementations;
using SkillSwap.Tests.Helpers;

namespace SkillSwap.Tests.Services
{
    [TestFixture]
    public class AdminServiceTests
    {
        private ApplicationDbContext dbContext = null!;
        private AdminService service = null!;

        private const string OwnerId =
            TestDbContextFactory.OwnerId;

        private const string LearnerId =
            TestDbContextFactory.LearnerId;

        [SetUp]
        public async Task SetUp()
        {
            dbContext = await TestDbContextFactory.CreateAsync();
            service = new AdminService(dbContext);
        }

        [TearDown]
        public async Task TearDown()
        {
            await dbContext.DisposeAsync();
        }

        private async Task<int> CreateBookingAsync(
            BookingStatus status)
        {
            var booking = new Booking
            {
                SkillId = 1,
                LearnerId = LearnerId,
                ScheduledAt = DateTime.UtcNow.AddDays(-1),
                CreatedAt = DateTime.UtcNow.AddDays(-2),
                Status = status,
                CreditCost = 5,
                DurationMinutes = 60
            };

            dbContext.Bookings.Add(booking);

            await dbContext.SaveChangesAsync();

            return booking.Id;
        }

        [Test]
        public async Task GetDashboardAsync_ReturnsCorrectUserCount()
        {
            var dashboard = await service.GetDashboardAsync();

            Assert.That(dashboard.TotalUsers, Is.EqualTo(2));
        }

        [Test]
        public async Task GetDashboardAsync_ReturnsCorrectSkillCounts()
        {
            var dashboard = await service.GetDashboardAsync();

            Assert.That(dashboard.TotalSkills, Is.EqualTo(3));
            Assert.That(dashboard.ActiveSkills, Is.EqualTo(2));
            Assert.That(dashboard.InactiveSkills, Is.EqualTo(1));
        }

        [Test]
        public async Task GetDashboardAsync_ReturnsCorrectCategoryCount()
        {
            var dashboard = await service.GetDashboardAsync();

            Assert.That(dashboard.TotalCategories, Is.EqualTo(2));
        }

        [Test]
        public async Task GetDashboardAsync_ReturnsCorrectTotalCredits()
        {
            var dashboard = await service.GetDashboardAsync();

            Assert.That(dashboard.TotalCredits, Is.EqualTo(40L));
        }

        [Test]
        public async Task GetDashboardAsync_NoBookings_ReturnsZeroCounts()
        {
            var dashboard = await service.GetDashboardAsync();

            Assert.That(dashboard.TotalBookings, Is.Zero);
            Assert.That(dashboard.PendingBookings, Is.Zero);
            Assert.That(dashboard.ConfirmedBookings, Is.Zero);
            Assert.That(dashboard.CompletedBookings, Is.Zero);
            Assert.That(dashboard.CancelledBookings, Is.Zero);
            Assert.That(dashboard.RejectedBookings, Is.Zero);
        }

        [Test]
        public async Task GetDashboardAsync_ReturnsCorrectBookingCounts()
        {
            await CreateBookingAsync(BookingStatus.Pending);
            await CreateBookingAsync(BookingStatus.Pending);

            await CreateBookingAsync(BookingStatus.Confirmed);
            await CreateBookingAsync(BookingStatus.Completed);
            await CreateBookingAsync(BookingStatus.Cancelled);
            await CreateBookingAsync(BookingStatus.Rejected);

            var dashboard = await service.GetDashboardAsync();

            Assert.That(dashboard.TotalBookings, Is.EqualTo(6));
            Assert.That(dashboard.PendingBookings, Is.EqualTo(2));
            Assert.That(dashboard.ConfirmedBookings, Is.EqualTo(1));
            Assert.That(dashboard.CompletedBookings, Is.EqualTo(1));
            Assert.That(dashboard.CancelledBookings, Is.EqualTo(1));
            Assert.That(dashboard.RejectedBookings, Is.EqualTo(1));
        }

        [Test]
        public async Task GetDashboardAsync_MissingBookingStatuses_ReturnZero()
        {
            await CreateBookingAsync(BookingStatus.Pending);

            var dashboard = await service.GetDashboardAsync();

            Assert.That(dashboard.TotalBookings, Is.EqualTo(1));
            Assert.That(dashboard.PendingBookings, Is.EqualTo(1));
            Assert.That(dashboard.ConfirmedBookings, Is.Zero);
            Assert.That(dashboard.CompletedBookings, Is.Zero);
            Assert.That(dashboard.CancelledBookings, Is.Zero);
            Assert.That(dashboard.RejectedBookings, Is.Zero);
        }

        [Test]
        public async Task GetDashboardAsync_NoReviews_ReturnsZero()
        {
            var dashboard = await service.GetDashboardAsync();

            Assert.That(dashboard.TotalReviews, Is.Zero);
        }

        [Test]
        public async Task GetDashboardAsync_ReturnsCorrectReviewCount()
        {
            int firstBooking =
                await CreateBookingAsync(BookingStatus.Completed);

            int secondBooking =
                await CreateBookingAsync(BookingStatus.Completed);

            dbContext.Reviews.AddRange(
                new Review
                {
                    BookingId = firstBooking,
                    Rating = 5,
                    Comment = "Great lesson",
                    CreatedAt = DateTime.UtcNow
                },
                new Review
                {
                    BookingId = secondBooking,
                    Rating = 4,
                    Comment = "Very useful",
                    CreatedAt = DateTime.UtcNow
                });

            await dbContext.SaveChangesAsync();

            var dashboard = await service.GetDashboardAsync();

            Assert.That(dashboard.TotalReviews, Is.EqualTo(2));
            Assert.That(dashboard.CompletedBookings, Is.EqualTo(2));
        }

        [Test]
        public async Task GetDashboardAsync_ReflectsUpdatedCreditBalances()
        {
            var owner = await dbContext.Users.FindAsync(OwnerId);
            var learner = await dbContext.Users.FindAsync(LearnerId);

            owner!.CreditBalance = 35;
            learner!.CreditBalance = 10;

            await dbContext.SaveChangesAsync();

            var dashboard = await service.GetDashboardAsync();

            Assert.That(dashboard.TotalCredits, Is.EqualTo(45L));
        }

        [Test]
        public async Task GetDashboardAsync_ReflectsDeactivatedSkill()
        {
            var skill = await dbContext.Skills.FindAsync(1);

            skill!.IsActive = false;

            await dbContext.SaveChangesAsync();

            var dashboard = await service.GetDashboardAsync();

            Assert.That(dashboard.TotalSkills, Is.EqualTo(3));
            Assert.That(dashboard.ActiveSkills, Is.EqualTo(1));
            Assert.That(dashboard.InactiveSkills, Is.EqualTo(2));
        }

        [Test]
        public async Task GetDashboardAsync_AllSkillsInactive_ReturnsZeroActive()
        {
            await dbContext.Skills.ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    s => s.IsActive, false));

            var dashboard = await service.GetDashboardAsync();

            Assert.That(dashboard.TotalSkills, Is.EqualTo(3));
            Assert.That(dashboard.ActiveSkills, Is.Zero);
            Assert.That(dashboard.InactiveSkills, Is.EqualTo(3));
        }

        [Test]
        public async Task GetDashboardAsync_AllSkillsActive_ReturnsZeroInactive()
        {
            await dbContext.Skills.ExecuteUpdateAsync(
                setters => setters.SetProperty(
                    s => s.IsActive, true));

            var dashboard = await service.GetDashboardAsync();

            Assert.That(dashboard.TotalSkills, Is.EqualTo(3));
            Assert.That(dashboard.ActiveSkills, Is.EqualTo(3));
            Assert.That(dashboard.InactiveSkills, Is.Zero);
        }

        [Test]
        public async Task GetDashboardAsync_ReflectsNewUser()
        {
            dbContext.Users.Add(new ApplicationUser
            {
                Id = "new-user",
                FullName = "New Test User",
                UserName = "new@test.com",
                Email = "new@test.com",
                CreditBalance = 20
            });

            await dbContext.SaveChangesAsync();

            var dashboard = await service.GetDashboardAsync();

            Assert.That(dashboard.TotalUsers, Is.EqualTo(3));
            Assert.That(dashboard.TotalCredits, Is.EqualTo(60L));
        }

        [Test]
        public async Task GetDashboardAsync_ReflectsNewCategory()
        {
            dbContext.Categories.Add(new Category
            {
                Name = "Music"
            });

            await dbContext.SaveChangesAsync();

            var dashboard = await service.GetDashboardAsync();

            Assert.That(dashboard.TotalCategories, Is.EqualTo(3));
        }

        [Test]
        public async Task GetDashboardAsync_ReflectsChangedBookingStatus()
        {
            int bookingId =
                await CreateBookingAsync(BookingStatus.Pending);

            var booking =
                await dbContext.Bookings.FindAsync(bookingId);

            booking!.Status = BookingStatus.Confirmed;

            await dbContext.SaveChangesAsync();

            var dashboard = await service.GetDashboardAsync();

            Assert.That(dashboard.TotalBookings, Is.EqualTo(1));
            Assert.That(dashboard.PendingBookings, Is.Zero);
            Assert.That(dashboard.ConfirmedBookings, Is.EqualTo(1));
        }
    }
}
