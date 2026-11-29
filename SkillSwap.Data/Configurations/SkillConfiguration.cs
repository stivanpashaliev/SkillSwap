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

            builder.HasOne(s => s.Category)
                .WithMany(c => c.Skills)
                .HasForeignKey(s => s.CategoryId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasOne(s => s.Owner)
                .WithMany(u => u.Skills)
                .HasForeignKey(s => s.OwnerId)
                .OnDelete(DeleteBehavior.Restrict);

            builder.HasIndex(s => s.Title);

            builder.HasIndex(s => new
            {
                s.CategoryId,
                s.IsActive
            });

            builder.HasIndex(s => s.CreatedAt);

            builder.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_Skill_CreditCost",
                    $"[CreditCost] BETWEEN {MinCreditCost} AND {MaxCreditCost}");

                t.HasCheckConstraint(
                    "CK_Skill_DurationMinutes",
                    "[DurationMinutes] > 0");

                t.HasCheckConstraint(
                    "CK_Skill_TitleLength",
                    $"LEN([Title]) >= {TitleMinLength}");

                t.HasCheckConstraint(
                    "CK_Skill_DescriptionLength",
                    $"LEN([Description]) >= {DescriptionMinLength}");

                t.HasCheckConstraint(
                    "CK_Skill_Level",
                    "[Level] BETWEEN 0 AND 3");
            });
        }
    }
}