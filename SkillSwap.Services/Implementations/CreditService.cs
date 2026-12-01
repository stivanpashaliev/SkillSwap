using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

using SkillSwap.Data;
using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;
using SkillSwap.Services.Interfaces;
using SkillSwap.Web.ViewModels.Credit;

namespace SkillSwap.Services.Implementations
{
    public class CreditService : ICreditService
    {
        private readonly ApplicationDbContext dbContext;

        public CreditService(ApplicationDbContext dbContext)
        {
            this.dbContext = dbContext;
        }

        public async Task<int> GetBalanceAsync(string userId)
        {
            int? balance = await dbContext.Users
                .AsNoTracking()
                .Where(u => u.Id == userId)
                .Select(u => (int?)u.CreditBalance)
                .FirstOrDefaultAsync();

            return balance ?? throw new InvalidOperationException(
                "The specified user does not exist.");
        }

        public async Task<CreditWalletViewModel> GetWalletAsync(
            string userId)
        {
            return new CreditWalletViewModel
            {
                Balance = await GetBalanceAsync(userId),

                Transactions = await dbContext.CreditTransactions
                    .AsNoTracking()
                    .Where(t => t.UserId == userId)
                    .OrderByDescending(t => t.CreatedAt)
                    .ThenByDescending(t => t.Id)
                    .Select(t => new CreditTransactionViewModel
                    {
                        Id = t.Id,
                        Amount = t.Amount,
                        Type = t.Type.ToString(),
                        BookingId = t.BookingId,

                        SkillTitle = t.Booking != null
                            ? t.Booking.Skill.Title
                            : null,

                        CreatedAt = t.CreatedAt
                    })
                    .ToListAsync()
            };
        }

        public async Task ReserveAsync(Booking booking)
        {
            EnsureTransaction();

            if (booking.Status != BookingStatus.Pending ||
                booking.CreditCost <= 0 ||
                booking.Id <= 0)
            {
                throw new InvalidOperationException(
                    "Invalid booking reservation.");
            }

            bool exists = await dbContext.CreditTransactions
                .AnyAsync(t => t.BookingId == booking.Id);

            if (exists)
            {
                throw new InvalidOperationException(
                    "Credits have already been reserved.");
            }

            await ApplyTransactionAsync(
                booking.LearnerId,
                -booking.CreditCost,
                TransactionType.Spent,
                booking.Id);
        }

        public async Task ReleaseAsync(Booking booking)
        {
            EnsureTransaction();

            if (booking.Status != BookingStatus.Confirmed)
            {
                throw new InvalidOperationException(
                    "The booking must be confirmed.");
            }

            await EnsureUnsettledReservationAsync(booking);

            string ownerId = await dbContext.Skills
                .Where(s => s.Id == booking.SkillId)
                .Select(s => s.OwnerId)
                .SingleAsync();

            await ApplyTransactionAsync(
                ownerId,
                booking.CreditCost,
                TransactionType.Earned,
                booking.Id);
        }

        public async Task RefundAsync(Booking booking)
        {
            EnsureTransaction();

            if (booking.Status != BookingStatus.Pending &&
                booking.Status != BookingStatus.Confirmed)
            {
                throw new InvalidOperationException(
                    "The booking cannot be refunded.");
            }

            await EnsureUnsettledReservationAsync(booking);

            await ApplyTransactionAsync(
                booking.LearnerId,
                booking.CreditCost,
                TransactionType.Refund,
                booking.Id);
        }

        private async Task EnsureUnsettledReservationAsync(
            Booking booking)
        {
            bool hasReservation = await dbContext.CreditTransactions
                .AnyAsync(t =>
                    t.BookingId == booking.Id &&
                    t.UserId == booking.LearnerId &&
                    t.Type == TransactionType.Spent &&
                    t.Amount == -booking.CreditCost);

            if (!hasReservation || booking.CreditCost <= 0)
            {
                throw new InvalidOperationException(
                    "No valid credit reservation was found.");
            }

            bool isSettled = await dbContext.CreditTransactions
                .AnyAsync(t =>
                    t.BookingId == booking.Id &&
                    (t.Type == TransactionType.Earned ||
                     t.Type == TransactionType.Refund));

            if (isSettled)
            {
                throw new InvalidOperationException(
                    "This booking has already been settled.");
            }
        }

        private async Task ApplyTransactionAsync(
            string userId,
            int amount,
            TransactionType type,
            int bookingId)
        {
            EnsureTransaction();

            if (amount == 0)
            {
                throw new ValidationException(
                    "Transaction amount cannot be zero.");
            }

            IQueryable<ApplicationUser> users = dbContext.Users
                .Where(u => u.Id == userId);

            if (amount < 0)
            {
                users = users.Where(u =>
                    u.CreditBalance >= -amount);
            }
            else
            {
                users = users.Where(u =>
                    u.CreditBalance <= int.MaxValue - amount);
            }

            string concurrencyStamp = Guid.NewGuid().ToString();

            int affectedRows = await users.ExecuteUpdateAsync(
                setters => setters
                    .SetProperty(
                        u => u.CreditBalance,
                        u => u.CreditBalance + amount)
                    .SetProperty(
                        u => u.ConcurrencyStamp,
                        concurrencyStamp));

            if (affectedRows != 1)
            {
                throw new ValidationException(
                    "The credit balance could not be updated.");
            }

            dbContext.CreditTransactions.Add(
                new CreditTransaction
                {
                    UserId = userId,
                    Amount = amount,
                    Type = type,
                    BookingId = bookingId,
                    CreatedAt = DateTime.UtcNow
                });

            await dbContext.SaveChangesAsync();
        }

        private void EnsureTransaction()
        {
            if (dbContext.Database.CurrentTransaction == null)
            {
                throw new InvalidOperationException(
                    "Credit operations require a database transaction.");
            }
        }
    }
}