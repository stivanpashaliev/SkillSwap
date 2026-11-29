using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkillSwap.Data.Models;
using static SkillSwap.Common.EntityValidationConstants.Skill;

namespace SkillSwap.Data.Configurations
{
    public class SkillConfiguration
        : IEntityTypeConfiguration<Skill>
    {
        public void Configure(EntityTypeBuilder<Skill> builder)
        {
            builder.HasKey(s => s.Id);

            builder.Property(s => s.Title)
                .IsRequired()
                .HasMaxLength(TitleMaxLength);

            builder.Property(s => s.Description)
                .IsRequired()
                .HasMaxLength(DescriptionMaxLength);

            builder.Property(s => s.Level)
                .IsRequired();

            builder.Property(s => s.CreditCost)
                .IsRequired();

            builder.Property(s => s.DurationMinutes)
                .IsRequired();

            builder.Property(s => s.IsActive)
                .IsRequired()
                .HasDefaultValue(true);

            builder.Property(s => s.CreatedAt)
                .IsRequired();

            builder.Property(s => s.CategoryId)
                .IsRequired();

            builder.Property(s => s.OwnerId)
                .IsRequired();
        }
    }
}