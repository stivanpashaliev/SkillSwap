
using Microsoft.EntityFrameworkCore;
using Microsoft.Data.SqlClient;

using SkillSwap.Data;
using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;
using SkillSwap.Tests.Helpers;

namespace SkillSwap.Tests.Integration
{
    [TestFixture]
    [Category("Integration")]
    [NonParallelizable]
    public class DatabaseConstraintTests
    {
        private ApplicationDbContext dbContext = null!;

        private const string OwnerId =
            SqlServerTestDbContextFactory.OwnerId;

        private const string LearnerId =
            SqlServerTestDbContextFactory.LearnerId;

        [SetUp]
        public async Task SetUp()
        {
            dbContext =
                await SqlServerTestDbContextFactory.CreateAsync();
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

        private void AssertDatabaseRejects(
            int expectedSqlError)
        {
            var exception =
                Assert.ThrowsAsync<DbUpdateException>(
                    async () => await dbContext.SaveChangesAsync());

            Assert.That(
                exception!.InnerException,
                Is.TypeOf<SqlException>());

            var sqlException =
                (SqlException)exception.InnerException!;

            Assert.That(
                sqlException.Number,
                Is.EqualTo(expectedSqlError));
        }

        private void AssertUniqueConstraintViolation()
        {
            var exception =
                Assert.ThrowsAsync<DbUpdateException>(
                    async () => await dbContext.SaveChangesAsync());

            Assert.That(
                exception!.InnerException,
                Is.TypeOf<SqlException>());

            var sqlException =
                (SqlException)exception.InnerException!;

            Assert.That(
                sqlException.Number,
                Is.EqualTo(2601).Or.EqualTo(2627));
        }

        private async Task<Booking> CreateBookingAsync()
        {
            int skillId = await dbContext.Skills
                .Select(s => s.Id)
                .SingleAsync();

            var booking = new Booking
            {
                SkillId = skillId,
                LearnerId = LearnerId,
                ScheduledAt = DateTime.UtcNow.AddDays(-1),
                CreatedAt = DateTime.UtcNow.AddDays(-2),
                CreditCost = 5,
                DurationMinutes = 60,
                Status = BookingStatus.Completed
            };

            dbContext.Bookings.Add(booking);

            await dbContext.SaveChangesAsync();

            return booking;
        }

        [Test]
        public async Task Migrations_AreSuccessfullyApplied()
        {
            var pendingMigrations =
                await dbContext.Database.GetPendingMigrationsAsync();

            var appliedMigrations =
                await dbContext.Database.GetAppliedMigrationsAsync();

            Assert.That(pendingMigrations, Is.Empty);
            Assert.That(appliedMigrations, Is.Not.Empty);
        }

        [Test]
        public async Task User_NegativeCreditBalance_IsRejected()
        {
            var user =
                await dbContext.Users.FindAsync(LearnerId);

            user!.CreditBalance = -1;

            AssertDatabaseRejects(547);
        }

        [TestCase(0)]
        [TestCase(-5)]
        [TestCase(101)]
        public async Task Skill_InvalidCreditCost_IsRejected(
            int creditCost)
        {
            var skill =
                await dbContext.Skills.SingleAsync();

            skill.CreditCost = creditCost;

            AssertDatabaseRejects(547);
        }

        [TestCase(0)]
        [TestCase(-60)]
        public async Task Skill_InvalidDuration_IsRejected(
            int duration)
        {
            var skill =
                await dbContext.Skills.SingleAsync();

            skill.DurationMinutes = duration;

            AssertDatabaseRejects(547);
        }

        [Test]
        public async Task Skill_TooShortTitle_IsRejected()
        {
            var skill =
                await dbContext.Skills.SingleAsync();

            skill.Title = "ABC";

            AssertDatabaseRejects(547);
        }

        [Test]
        public async Task Skill_TooShortDescription_IsRejected()
        {
            var skill =
                await dbContext.Skills.SingleAsync();

            skill.Description = "Short";

            AssertDatabaseRejects(547);
        }

        [Test]
        public async Task Skill_InvalidLevel_IsRejected()
        {
            var skill =
                await dbContext.Skills.SingleAsync();

            skill.Level = (SkillLevel)999;

            AssertDatabaseRejects(547);
        }

        [Test]
        public async Task Booking_InvalidDuration_IsRejected()
        {
            var booking = await CreateBookingAsync();

            booking.DurationMinutes = 0;

            AssertDatabaseRejects(547);
        }

        [Test]
        public async Task Booking_InvalidStatus_IsRejected()
        {
            var booking = await CreateBookingAsync();

            booking.Status = (BookingStatus)999;

            AssertDatabaseRejects(547);
        }

        [Test]
        public async Task Booking_InvalidCreditCost_IsRejected()
        {
            var booking = await CreateBookingAsync();

            booking.CreditCost = 0;

            AssertDatabaseRejects(547);
        }

        [Test]
        public async Task Booking_InvalidSkillForeignKey_IsRejected()
        {
            var booking = await CreateBookingAsync();

            booking.SkillId = int.MaxValue;

            AssertDatabaseRejects(547);
        }

        [Test]
        public async Task Booking_InvalidLearnerForeignKey_IsRejected()
        {
            var booking = await CreateBookingAsync();

            booking.LearnerId = "nonexistent-user";

            AssertDatabaseRejects(547);
        }

        [TestCase(0)]
        [TestCase(6)]
        public async Task Review_InvalidRating_IsRejected(
            int rating)
        {
            var booking = await CreateBookingAsync();

            dbContext.Reviews.Add(new Review
            {
                BookingId = booking.Id,
                Rating = rating,
                CreatedAt = DateTime.UtcNow
            });

            AssertDatabaseRejects(547);
        }

        [Test]
        public async Task Review_DuplicateBookingReview_IsRejected()
        {
            var booking = await CreateBookingAsync();

            dbContext.Reviews.Add(new Review
            {
                BookingId = booking.Id,
                Rating = 5,
                CreatedAt = DateTime.UtcNow
            });

            await dbContext.SaveChangesAsync();

            dbContext.ChangeTracker.Clear();

            dbContext.Reviews.Add(new Review
            {
                BookingId = booking.Id,
                Rating = 4,
                CreatedAt = DateTime.UtcNow
            });

            AssertUniqueConstraintViolation();
        }

        [Test]
        public void Category_DuplicateName_IsRejected()
        {
            dbContext.Categories.Add(new Category
            {
                Name = "Programming"
            });

            AssertUniqueConstraintViolation();
        }

        [Test]
        public async Task Favorite_DuplicateCompositeKey_IsRejected()
        {
            int skillId = await dbContext.Skills
                .Select(s => s.Id)
                .SingleAsync();

            dbContext.Favorites.Add(new Favorite
            {
                UserId = LearnerId,
                SkillId = skillId
            });

            await dbContext.SaveChangesAsync();

            dbContext.ChangeTracker.Clear();

            dbContext.Favorites.Add(new Favorite
            {
                UserId = LearnerId,
                SkillId = skillId
            });

            AssertUniqueConstraintViolation();
        }

        [Test]
        public void CreditTransaction_ZeroAmount_IsRejected()
        {
            dbContext.CreditTransactions.Add(
                new CreditTransaction
                {
                    UserId = LearnerId,
                    Amount = 0,
                    Type = TransactionType.InitialBonus,
                    CreatedAt = DateTime.UtcNow
                });

            AssertDatabaseRejects(547);
        }

        [Test]
        public void CreditTransaction_InvalidType_IsRejected()
        {
            dbContext.CreditTransactions.Add(
                new CreditTransaction
                {
                    UserId = LearnerId,
                    Amount = 5,
                    Type = (TransactionType)999,
                    CreatedAt = DateTime.UtcNow
                });

            AssertDatabaseRejects(547);
        }

        [Test]
        public async Task CreditTransaction_DuplicateIndexedValues_IsRejected()
        {
            var booking = await CreateBookingAsync();

            DateTime createdAt = DateTime.UtcNow;

            dbContext.CreditTransactions.Add(
                new CreditTransaction
                {
                    UserId = LearnerId,
                    BookingId = booking.Id,
                    Amount = -5,
                    Type = TransactionType.Spent,
                    CreatedAt = createdAt
                });

            await dbContext.SaveChangesAsync();

            dbContext.ChangeTracker.Clear();

            dbContext.CreditTransactions.Add(
                new CreditTransaction
                {
                    UserId = LearnerId,
                    BookingId = booking.Id,
                    Amount = -5,
                    Type = TransactionType.Spent,
                    CreatedAt = createdAt
                });

            AssertUniqueConstraintViolation();
        }
    }
}
