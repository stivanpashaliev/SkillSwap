using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using SkillSwap.Data.Models;
using static SkillSwap.Common.EntityValidationConstants.ApplicationUser;

namespace SkillSwap.Data.Configurations
{
    public class ApplicationUserConfiguration
        : IEntityTypeConfiguration<ApplicationUser>
    {
        public void Configure(EntityTypeBuilder<ApplicationUser> builder)
        {
            builder.Property(u => u.FullName)
                .IsRequired()
                .HasMaxLength(FullNameMaxLength);

            builder.Property(u => u.Bio)
                .IsRequired(false)
                .HasMaxLength(BioMaxLength);

            builder.Property(u => u.CreditBalance)
                .IsRequired()
                .HasDefaultValue(0);

            builder.Property(u => u.CreatedAt)
                .IsRequired();

            builder.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_ApplicationUser_CreditBalance",
                    "[CreditBalance] >= 0");
            });
        }
    }
}