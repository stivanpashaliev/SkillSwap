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
        }
    }
}