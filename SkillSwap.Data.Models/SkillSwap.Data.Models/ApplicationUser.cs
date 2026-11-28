using Microsoft.AspNetCore.Identity;
using System.ComponentModel.DataAnnotations;

using static SkillSwap.Common.EntityValidationConstants.ApplicationUser;

namespace SkillSwap.Data.Models
{
    public class ApplicationUser : IdentityUser
    {
        [MaxLength(FullNameMaxLength)]
        public string FullName { get; set; } = string.Empty;

        [MaxLength(BioMaxLength)]
        public string? Bio { get; set; }

        public int CreditBalance { get; set; } = 0;

        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

        public ICollection<Skill> Skills { get; set; }
            = new HashSet<Skill>();

        public ICollection<Booking> Bookings { get; set; }
            = new HashSet<Booking>();

        public ICollection<CreditTransaction> Transactions { get; set; }
            = new HashSet<CreditTransaction>();

        public ICollection<Notification> Notifications { get; set; }
            = new HashSet<Notification>();

        public ICollection<Favorite> Favorites { get; set; }
            = new HashSet<Favorite>();
    }
}