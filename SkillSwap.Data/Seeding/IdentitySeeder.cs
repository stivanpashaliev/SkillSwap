
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using SkillSwap.Data.Models;

using static SkillSwap.Common.ApplicationConstants;

namespace SkillSwap.Data.Seeding
{
    public class IdentitySeeder
    {
        public async Task SeedAsync(
            RoleManager<IdentityRole> roleManager,
            UserManager<ApplicationUser> userManager,
            string? adminEmail,
            string? adminPassword)
        {
            string[] roles =
            {
                UserRoleName,
                AdministratorRoleName
            };

            foreach (var roleName in roles)
            {
                if (!await roleManager.RoleExistsAsync(roleName))
                {
                    var result = await roleManager.CreateAsync(
                        new IdentityRole(roleName));

                    EnsureSucceeded(result);
                }
            }

            // Assign the User role to existing users.
            var users = await userManager.Users.ToListAsync();

            foreach (var user in users)
            {
                if (!await userManager.IsInRoleAsync(
                        user, UserRoleName) &&
                    !await userManager.IsInRoleAsync(
                        user, AdministratorRoleName))
                {
                    var result = await userManager.AddToRoleAsync(
                        user, UserRoleName);

                    EnsureSucceeded(result);
                }
            }

            // Skip administrator creation if credentials
            // have not been configured.
            if (string.IsNullOrWhiteSpace(adminEmail) ||
                string.IsNullOrWhiteSpace(adminPassword))
            {
                return;
            }

            var admin = await userManager.FindByEmailAsync(
                adminEmail);

            if (admin == null)
            {
                admin = new ApplicationUser
                {
                    FullName = "SkillSwap Administrator",
                    UserName = adminEmail,
                    Email = adminEmail,
                    EmailConfirmed = true,
                    CreditBalance = 0,
                    CreatedAt = DateTime.UtcNow
                };

                var result = await userManager.CreateAsync(
                    admin, adminPassword);

                EnsureSucceeded(result);
            }
            else if (!await userManager.IsInRoleAsync(
                         admin, AdministratorRoleName))
            {
                throw new InvalidOperationException(
                    "The administrator email is already in use.");
            }

            if (!await userManager.IsInRoleAsync(
                    admin, AdministratorRoleName))
            {
                var result = await userManager.AddToRoleAsync(
                    admin, AdministratorRoleName);

                EnsureSucceeded(result);
            }
        }

        private static void EnsureSucceeded(
            IdentityResult result)
        {
            if (!result.Succeeded)
            {
                throw new InvalidOperationException(
                    string.Join("; ",
                        result.Errors.Select(e => e.Description)));
            }
        }
    }
}
