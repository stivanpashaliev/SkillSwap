
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

using SkillSwap.Data;
using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;
using SkillSwap.Services.Implementations;
using SkillSwap.Tests.Helpers;

namespace SkillSwap.Tests.Services
{
    [TestFixture]
    public class CreditServiceTests
    {
        private ApplicationDbContext dbContext = null!;
        private CreditService service = null!;

        private const string OwnerId =
            TestDbContextFactory.OwnerId;

        private const string LearnerId =
            TestDbContextFactory.LearnerId;

        [SetUp]
        public async Task SetUp()
        {
            dbContext = await TestDbContextFactory.CreateAsync();
            service = new CreditService(dbContext);
        }

        [TearDown]
        public async Task TearDown()
        {
            await dbContext.DisposeAsync();
        }

        private async Task<Booking> CreateBookingAsync(
            int creditCost = 5)
        {
            var booking = new Booking
            {
                SkillId = 1,
                LearnerId = LearnerId,
                ScheduledAt = DateTime.UtcNow.AddDays(1),
                CreatedAt = DateTime.UtcNow,
                Status = BookingStatus.Pending,
                CreditCost = creditCost,
                DurationMinutes = 60
            };

            dbContext.Bookings.Add(booking);
            await dbContext.SaveChangesAsync();

            return booking;
        }

        [Test]
        public async Task GetBalanceAsync_ReturnsCorrectBalance()
        {
            var balance = await service.GetBalanceAsync(LearnerId);

            Assert.That(balance, Is.EqualTo(20));
        }

        [Test]
        public void GetBalanceAsync_UnknownUser_ThrowsException()
        {
            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await service.GetBalanceAsync("unknown-user"));
        }

        [Test]
        public async Task GetWalletAsync_ReturnsEmptyWallet()
        {
            var wallet = await service.GetWalletAsync(LearnerId);

            Assert.That(wallet.Balance, Is.EqualTo(20));
            Assert.That(wallet.Transactions, Is.Empty);
        }

        [Test]
        public async Task ReserveAsync_DeductsCredits()
        {
            var booking = await CreateBookingAsync();

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            await service.ReserveAsync(booking);
            await transaction.CommitAsync();

            Assert.That(
                await service.GetBalanceAsync(LearnerId),
                Is.EqualTo(15));

            var creditTransaction =
                await dbContext.CreditTransactions.SingleAsync();

            Assert.That(creditTransaction.Amount, Is.EqualTo(-5));
            Assert.That(creditTransaction.Type,
                Is.EqualTo(TransactionType.Spent));
            Assert.That(creditTransaction.UserId, Is.EqualTo(LearnerId));
            Assert.That(creditTransaction.BookingId, Is.EqualTo(booking.Id));
        }

        [Test]
        public async Task ReserveAsync_InsufficientCredits_ThrowsException()
        {
            var booking = await CreateBookingAsync(25);

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.ReserveAsync(booking));

            await transaction.RollbackAsync();

            Assert.That(
                await service.GetBalanceAsync(LearnerId),
                Is.EqualTo(20));

            Assert.That(
                await dbContext.CreditTransactions.CountAsync(),
                Is.Zero);
        }

        [Test]
        public async Task ReserveAsync_DuplicateReservation_ThrowsException()
        {
            var booking = await CreateBookingAsync();

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            await service.ReserveAsync(booking);

            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await service.ReserveAsync(booking));

            await transaction.CommitAsync();

            Assert.That(
                await service.GetBalanceAsync(LearnerId),
                Is.EqualTo(15));

            Assert.That(
                await dbContext.CreditTransactions.CountAsync(),
                Is.EqualTo(1));
        }

        [Test]
        public async Task ReserveAsync_InvalidStatus_ThrowsException()
        {
            var booking = await CreateBookingAsync();
            booking.Status = BookingStatus.Completed;

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await service.ReserveAsync(booking));
        }

        [Test]
        public async Task RefundAsync_RestoresLearnerBalance()
        {
            var booking = await CreateBookingAsync();

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            await service.ReserveAsync(booking);
            await service.RefundAsync(booking);

            await transaction.CommitAsync();

            Assert.That(
                await service.GetBalanceAsync(LearnerId),
                Is.EqualTo(20));

            var refund = await dbContext.CreditTransactions
                .SingleAsync(t => t.Type == TransactionType.Refund);

            Assert.That(refund.Amount, Is.EqualTo(5));
            Assert.That(refund.UserId, Is.EqualTo(LearnerId));
        }

        [Test]
        public async Task RefundAsync_DuplicateRefund_ThrowsException()
        {
            var booking = await CreateBookingAsync();

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            await service.ReserveAsync(booking);
            await service.RefundAsync(booking);

            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await service.RefundAsync(booking));

            await transaction.CommitAsync();

            Assert.That(
                await service.GetBalanceAsync(LearnerId),
                Is.EqualTo(20));

            Assert.That(
                await dbContext.CreditTransactions.CountAsync(),
                Is.EqualTo(2));
        }

        [Test]
        public async Task RefundAsync_WithoutReservation_ThrowsException()
        {
            var booking = await CreateBookingAsync();

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await service.RefundAsync(booking));
        }

        [Test]
        public async Task ReleaseAsync_TransfersCreditsToOwner()
        {
            var booking = await CreateBookingAsync();

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            await service.ReserveAsync(booking);

            booking.Status = BookingStatus.Confirmed;
            await dbContext.SaveChangesAsync();

            await service.ReleaseAsync(booking);
            await transaction.CommitAsync();

            Assert.That(
                await service.GetBalanceAsync(OwnerId),
                Is.EqualTo(25));

            Assert.That(
                await service.GetBalanceAsync(LearnerId),
                Is.EqualTo(15));

            var earned = await dbContext.CreditTransactions
                .SingleAsync(t => t.Type == TransactionType.Earned);

            Assert.That(earned.Amount, Is.EqualTo(5));
            Assert.That(earned.UserId, Is.EqualTo(OwnerId));
        }

        [Test]
        public async Task ReleaseAsync_DuplicateRelease_ThrowsException()
        {
            var booking = await CreateBookingAsync();

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            await service.ReserveAsync(booking);

            booking.Status = BookingStatus.Confirmed;
            await dbContext.SaveChangesAsync();

            await service.ReleaseAsync(booking);

            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await service.ReleaseAsync(booking));

            await transaction.CommitAsync();

            Assert.That(
                await service.GetBalanceAsync(OwnerId),
                Is.EqualTo(25));

            Assert.That(
                await dbContext.CreditTransactions.CountAsync(),
                Is.EqualTo(2));
        }

        [Test]
        public async Task ReleaseAsync_PendingBooking_ThrowsException()
        {
            var booking = await CreateBookingAsync();

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            await service.ReserveAsync(booking);

            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await service.ReleaseAsync(booking));
        }

        [Test]
        public async Task ReleaseAsync_AlreadyRefunded_ThrowsException()
        {
            var booking = await CreateBookingAsync();

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            await service.ReserveAsync(booking);
            await service.RefundAsync(booking);

            booking.Status = BookingStatus.Confirmed;

            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await service.ReleaseAsync(booking));

            Assert.That(
                await service.GetBalanceAsync(OwnerId),
                Is.EqualTo(20));
        }

        [Test]
        public async Task CreditOperations_WithoutTransaction_ThrowException()
        {
            var booking = await CreateBookingAsync();

            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await service.ReserveAsync(booking));

            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await service.RefundAsync(booking));

            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await service.ReleaseAsync(booking));
        }

        [Test]
        public async Task GetWalletAsync_ReturnsCorrectTransactions()
        {
            var booking = await CreateBookingAsync();

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            await service.ReserveAsync(booking);
            await transaction.CommitAsync();

            var wallet = await service.GetWalletAsync(LearnerId);
            var entry = wallet.Transactions.Single();

            Assert.That(wallet.Balance, Is.EqualTo(15));
            Assert.That(entry.Amount, Is.EqualTo(-5));
            Assert.That(entry.Type, Is.EqualTo("Spent"));
            Assert.That(entry.SkillTitle, Is.EqualTo("Python Programming"));

            var ownerWallet = await service.GetWalletAsync(OwnerId);

            Assert.That(ownerWallet.Transactions, Is.Empty);
        }

        [Test]
        public async Task ReserveAsync_Rollback_RestoresBalance()
        {
            var booking = await CreateBookingAsync();

            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            await service.ReserveAsync(booking);
            await transaction.RollbackAsync();

            dbContext.ChangeTracker.Clear();

            Assert.That(
                await service.GetBalanceAsync(LearnerId),
                Is.EqualTo(20));

            Assert.That(
                await dbContext.CreditTransactions.CountAsync(),
                Is.Zero);
        }
    }
}
