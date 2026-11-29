using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkillSwap.Data.Models;
using static SkillSwap.Common.EntityValidationConstants.Review;

namespace SkillSwap.Data.Configurations
{
    public class ReviewConfiguration
        : IEntityTypeConfiguration<Review>
    {
        public void Configure(EntityTypeBuilder<Review> builder)
        {
            builder.HasKey(r => r.Id);

            builder.Property(r => r.BookingId)
                .IsRequired();

            builder.Property(r => r.Rating)
                .IsRequired();

            builder.Property(r => r.Comment)
                .IsRequired(false)
                .HasMaxLength(CommentMaxLength);

            builder.Property(r => r.CreatedAt)
                .IsRequired();

            builder.HasIndex(r => r.BookingId)
                .IsUnique();


            builder.HasOne(r => r.Booking)
                .WithOne(b => b.Review)
                .HasForeignKey<Review>(r => r.BookingId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_Review_Rating",
                    $"[Rating] BETWEEN {MinRating} AND {MaxRating}");
            });
        }
    }
}