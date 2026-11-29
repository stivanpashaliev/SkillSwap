using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkillSwap.Data.Models;

namespace SkillSwap.Data.Configurations
{
    public class FavoriteConfiguration
        : IEntityTypeConfiguration<Favorite>
    {
        public void Configure(EntityTypeBuilder<Favorite> builder)
        {
            builder.Property(f => f.UserId)
                .IsRequired();

            builder.Property(f => f.SkillId)
                .IsRequired();

            builder.Property(f => f.CreatedAt)
                .IsRequired();

            builder.HasOne(f => f.User)
                .WithMany(u => u.Favorites)
                .HasForeignKey(f => f.UserId)
                .OnDelete(DeleteBehavior.Cascade);

            builder.HasOne(f => f.Skill)
                .WithMany(s => s.Favorites)
                .HasForeignKey(f => f.SkillId)
                .OnDelete(DeleteBehavior.Cascade);
        }
    }
}