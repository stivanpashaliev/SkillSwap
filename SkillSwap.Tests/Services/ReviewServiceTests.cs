
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

using SkillSwap.Data;
using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;
using SkillSwap.Services.Implementations;
using SkillSwap.Tests.Helpers;
using SkillSwap.Web.ViewModels.Review;

namespace SkillSwap.Tests.Services
{
    [TestFixture]
    public class ReviewServiceTests
    {
        private ApplicationDbContext dbContext = null!;
        private ReviewService service = null!;

        private const string OwnerId =
            TestDbContextFactory.OwnerId;

        private const string LearnerId =
            TestDbContextFactory.LearnerId;

        [SetUp]
        public async Task SetUp()
        {
            dbContext = await TestDbContextFactory.CreateAsync();

            service = new ReviewService(
                dbContext,
                new NotificationService(dbContext));
        }

        [TearDown]
        public async Task TearDown()
        {
            await dbContext.DisposeAsync();
        }

        private async Task<int> CreateBookingAsync(
            BookingStatus status = BookingStatus.Completed,
            int skillId = 1)
        {
            var skill = await dbContext.Skills.FindAsync(skillId);

            var booking = new Booking
            {
                SkillId = skillId,
                LearnerId = LearnerId,
                Status = status,
                ScheduledAt = DateTime.UtcNow.AddDays(-1),
                CreatedAt = DateTime.UtcNow.AddDays(-2),
                CreditCost = skill!.CreditCost,
                DurationMinutes = skill.DurationMinutes
            };

            dbContext.Bookings.Add(booking);
            await dbContext.SaveChangesAsync();

            return booking.Id;
        }

        private ReviewFormModel CreateModel(
            int bookingId,
            int rating = 5,
            string? comment = "Excellent lesson!")
        {
            return new ReviewFormModel
            {
                BookingId = bookingId,
                Rating = rating,
                Comment = comment
            };
        }

        [Test]
        public async Task CreateAsync_ValidReview_CreatesReview()
        {
            int bookingId = await CreateBookingAsync();

            int reviewId = await service.CreateAsync(
                CreateModel(bookingId), LearnerId);

            var review = await dbContext.Reviews
                .AsNoTracking()
                .SingleAsync(r => r.Id == reviewId);

            Assert.That(review.BookingId, Is.EqualTo(bookingId));
            Assert.That(review.Rating, Is.EqualTo(5));
            Assert.That(review.Comment, Is.EqualTo("Excellent lesson!"));
        }

        [Test]
        public async Task CreateAsync_TrimsComment()
        {
            int bookingId = await CreateBookingAsync();

            await service.CreateAsync(
                CreateModel(bookingId, 5, "  Great lesson!  "),
                LearnerId);

            var review = await dbContext.Reviews.SingleAsync();

            Assert.That(review.Comment, Is.EqualTo("Great lesson!"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public async Task CreateAsync_EmptyComment_StoresNull(
            string? comment)
        {
            int bookingId = await CreateBookingAsync();

            await service.CreateAsync(
                CreateModel(bookingId, 5, comment),
                LearnerId);

            var review = await dbContext.Reviews.SingleAsync();

            Assert.That(review.Comment, Is.Null);
        }

        [Test]
        public async Task CreateAsync_NotifiesSkillOwner()
        {
            int bookingId = await CreateBookingAsync();

            await service.CreateAsync(
                CreateModel(bookingId), LearnerId);

            var notification =
                await dbContext.Notifications.SingleAsync();

            Assert.That(notification.UserId, Is.EqualTo(OwnerId));
            Assert.That(notification.IsRead, Is.False);
            Assert.That(notification.Message, Does.Contain("5-star"));
            Assert.That(notification.Message,
                Does.Contain("Python Programming"));
        }

        [TestCase(0)]
        [TestCase(-1)]
        [TestCase(6)]
        public async Task CreateAsync_InvalidRating_ThrowsException(
            int rating)
        {
            int bookingId = await CreateBookingAsync();

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    CreateModel(bookingId, rating), LearnerId));

            Assert.That(
                await dbContext.Reviews.CountAsync(),
                Is.Zero);
        }

        [Test]
        public async Task CreateAsync_TooLongComment_ThrowsException()
        {
            int bookingId = await CreateBookingAsync();

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    CreateModel(bookingId, 5, new string('a', 1001)),
                    LearnerId));
        }

        [TestCase(BookingStatus.Pending)]
        [TestCase(BookingStatus.Confirmed)]
        [TestCase(BookingStatus.Cancelled)]
        [TestCase(BookingStatus.Rejected)]
        public async Task CreateAsync_IncompleteBooking_ThrowsException(
            BookingStatus status)
        {
            int bookingId = await CreateBookingAsync(status);

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    CreateModel(bookingId), LearnerId));

            Assert.That(
                await dbContext.Reviews.CountAsync(),
                Is.Zero);
        }

        [Test]
        public async Task CreateAsync_OwnerCannotReviewOwnSkill()
        {
            int bookingId = await CreateBookingAsync();

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    CreateModel(bookingId), OwnerId));
        }

        [Test]
        public async Task CreateAsync_UnknownUser_ThrowsException()
        {
            int bookingId = await CreateBookingAsync();

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    CreateModel(bookingId), "unknown-user"));
        }

        [Test]
        public void CreateAsync_MissingBooking_ThrowsException()
        {
            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    CreateModel(999), LearnerId));
        }

        [Test]
        public async Task CreateAsync_DuplicateReview_ThrowsException()
        {
            int bookingId = await CreateBookingAsync();

            await service.CreateAsync(
                CreateModel(bookingId), LearnerId);

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    CreateModel(bookingId), LearnerId));

            Assert.That(
                await dbContext.Reviews.CountAsync(),
                Is.EqualTo(1));

            Assert.That(
                await dbContext.Notifications.CountAsync(),
                Is.EqualTo(1));
        }

        [Test]
        public async Task CanReviewAsync_CompletedBooking_ReturnsTrue()
        {
            int bookingId = await CreateBookingAsync();

            Assert.That(
                await service.CanReviewAsync(bookingId, LearnerId),
                Is.True);
        }

        [Test]
        public async Task CanReviewAsync_AlreadyReviewed_ReturnsFalse()
        {
            int bookingId = await CreateBookingAsync();

            await service.CreateAsync(
                CreateModel(bookingId), LearnerId);

            Assert.That(
                await service.CanReviewAsync(bookingId, LearnerId),
                Is.False);
        }

        [Test]
        public async Task CanReviewAsync_WrongUser_ReturnsFalse()
        {
            int bookingId = await CreateBookingAsync();

            Assert.That(
                await service.CanReviewAsync(bookingId, OwnerId),
                Is.False);
        }

        [Test]
        public async Task ExistsAsync_ReturnsCorrectResult()
        {
            int bookingId = await CreateBookingAsync();

            Assert.That(
                await service.ExistsAsync(bookingId),
                Is.False);

            await service.CreateAsync(
                CreateModel(bookingId), LearnerId);

            Assert.That(
                await service.ExistsAsync(bookingId),
                Is.True);
        }

        [Test]
        public async Task GetBySkillIdAsync_ReturnsOnlyMatchingReviews()
        {
            int firstBooking = await CreateBookingAsync(skillId: 1);
            int secondBooking = await CreateBookingAsync(skillId: 2);

            await service.CreateAsync(
                CreateModel(firstBooking), LearnerId);

            await service.CreateAsync(
                CreateModel(secondBooking), LearnerId);

            var reviews = await service.GetBySkillIdAsync(1);
            var review = reviews.Single();

            Assert.That(review.SkillId, Is.EqualTo(1));
            Assert.That(review.BookingId, Is.EqualTo(firstBooking));
            Assert.That(review.SkillTitle, Is.EqualTo("Python Programming"));
            Assert.That(review.ReviewerId, Is.EqualTo(LearnerId));
            Assert.That(review.ReviewerName, Is.EqualTo("Test Learner"));
        }

        [Test]
        public async Task GetByOwnerIdAsync_ReturnsOwnerReviews()
        {
            int bookingId = await CreateBookingAsync();

            await service.CreateAsync(
                CreateModel(bookingId), LearnerId);

            Assert.That(
                await service.GetByOwnerIdAsync(OwnerId),
                Has.Exactly(1).Items);

            Assert.That(
                await service.GetByOwnerIdAsync(LearnerId),
                Is.Empty);
        }

        [Test]
        public async Task GetMyReviewsAsync_ReturnsLearnerReviews()
        {
            int bookingId = await CreateBookingAsync();

            await service.CreateAsync(
                CreateModel(bookingId), LearnerId);

            var reviews = await service.GetMyReviewsAsync(LearnerId);

            Assert.That(reviews.Single().BookingId,
                Is.EqualTo(bookingId));

            Assert.That(
                await service.GetMyReviewsAsync(OwnerId),
                Is.Empty);
        }

        [Test]
        public async Task GetSkillSummaryAsync_CalculatesAverageRating()
        {
            int firstBooking = await CreateBookingAsync();
            int secondBooking = await CreateBookingAsync();
            int thirdBooking = await CreateBookingAsync();

            await service.CreateAsync(
                CreateModel(firstBooking, 5), LearnerId);

            await service.CreateAsync(
                CreateModel(secondBooking, 4), LearnerId);

            await service.CreateAsync(
                CreateModel(thirdBooking, 4), LearnerId);

            var summary = await service.GetSkillSummaryAsync(1);

            Assert.That(summary.TotalReviews, Is.EqualTo(3));
            Assert.That(summary.AverageRating, Is.EqualTo(4.3));
        }

        [Test]
        public async Task GetSkillSummaryAsync_NoReviews_ReturnsZero()
        {
            var summary = await service.GetSkillSummaryAsync(1);

            Assert.That(summary.TotalReviews, Is.Zero);
            Assert.That(summary.AverageRating, Is.Zero);
        }

        [Test]
        public async Task GetOwnerSummaryAsync_CalculatesAcrossSkills()
        {
            int firstBooking = await CreateBookingAsync(skillId: 1);
            int secondBooking = await CreateBookingAsync(skillId: 2);

            await service.CreateAsync(
                CreateModel(firstBooking, 5), LearnerId);

            await service.CreateAsync(
                CreateModel(secondBooking, 3), LearnerId);

            var summary = await service.GetOwnerSummaryAsync(OwnerId);

            Assert.That(summary.TotalReviews, Is.EqualTo(2));
            Assert.That(summary.AverageRating, Is.EqualTo(4.0));
        }

        [Test]
        public async Task GetOwnerSummaryAsync_NoReviews_ReturnsZero()
        {
            var summary =
                await service.GetOwnerSummaryAsync(LearnerId);

            Assert.That(summary.TotalReviews, Is.Zero);
            Assert.That(summary.AverageRating, Is.Zero);
        }
    }
}
