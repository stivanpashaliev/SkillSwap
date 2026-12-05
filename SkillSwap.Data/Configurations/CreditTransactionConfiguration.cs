using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkillSwap.Data.Models;

namespace SkillSwap.Data.Configurations
{
    public class CreditTransactionConfiguration
        : IEntityTypeConfiguration<CreditTransaction>
    {
        public void Configure(
            EntityTypeBuilder<CreditTransaction> builder)
        {
            builder.HasKey(t => t.Id);

            builder.Property(t => t.UserId)
                .IsRequired();

            builder.Property(t => t.Amount)
                .IsRequired();

            builder.Property(t => t.Type)
                .IsRequired();

            builder.Property(t => t.BookingId)
                .IsRequired(false);

            builder.Property(t => t.CreatedAt)
                .IsRequired();

            builder.HasOne(t => t.User)
                .WithMany(u => u.Transactions)
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(t => t.Booking)
                .WithMany()
                .HasForeignKey(t => t.BookingId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(t => new
            {
                t.UserId,
                t.CreatedAt
            });

            builder.HasIndex(t => new
            {
                t.BookingId,
                t.Type
            })
                .IsUnique()
                .HasFilter("[BookingId] IS NOT NULL");

            builder.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_CreditTransaction_Amount",
                    "[Amount] <> 0");

                t.HasCheckConstraint(
                    "CK_CreditTransaction_Type",
                    "[Type] BETWEEN 0 AND 3");
            });
        }
    }
}