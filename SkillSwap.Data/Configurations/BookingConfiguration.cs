using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;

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

            builder.HasOne(b => b.Skill)
                .WithMany(s => s.Bookings)
                .HasForeignKey(b => b.SkillId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(b => b.Learner)
                .WithMany(u => u.Bookings)
                .HasForeignKey(b => b.LearnerId)
                .OnDelete(DeleteBehavior.Restrict);
        }
    }
}