using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;
using static SkillSwap.Common.EntityValidationConstants.Skill;

namespace SkillSwap.Data.Configurations
{
    public class BookingConfiguration
        : IEntityTypeConfiguration<Booking>
    {
        public void Configure(EntityTypeBuilder<Booking> builder)
        {
            builder.HasKey(b => b.Id);

            builder.Property(b => b.SkillId)
                .IsRequired();

            builder.Property(b => b.LearnerId)
                .IsRequired();

            builder.Property(b => b.ScheduledAt)
                .IsRequired();

            builder.Property(b => b.CreatedAt)
                .IsRequired();

            builder.Property(b => b.Status)
                .IsRequired()
                .HasDefaultValue(BookingStatus.Pending);

            builder.Property(b => b.CreditCost)
                .IsRequired();

            builder.Property(b => b.DurationMinutes)
                .IsRequired();

            builder.HasOne(b => b.Skill)
                .WithMany(s => s.Bookings)
                .HasForeignKey(b => b.SkillId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(b => b.Learner)
                .WithMany(u => u.Bookings)
                .HasForeignKey(b => b.LearnerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(b => new
            {
                b.SkillId,
                b.ScheduledAt
            });

            builder.HasIndex(b => new
            {
                b.LearnerId,
                b.Status
            });

            builder.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_Booking_CreditCost",
                    $"[CreditCost] BETWEEN {MinCreditCost} AND {MaxCreditCost}");

                t.HasCheckConstraint(
                    "CK_Booking_Status",
                    "[Status] BETWEEN 0 AND 4");

                t.HasCheckConstraint(
                    "CK_Booking_DurationMinutes",
                    "[DurationMinutes] > 0");
            });
        }
    }
}