
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;

using static SkillSwap.Common.ApplicationConstants;

namespace SkillSwap.Data.Seeding
{
    public class DemoDataSeeder
    {
        public async Task SeedAsync(
            ApplicationDbContext dbContext,
            UserManager<ApplicationUser> userManager,
            string password)
        {
            await using var transaction =
                await dbContext.Database.BeginTransactionAsync();

            // Seed demonstration users.
            var alex = await CreateUserAsync(
                userManager,
                "skillswap-demo-alex",
                "alex@demo.skillswap.test",
                "Alex Morgan",
                "Software developer passionate about teaching programming.",
                password);

            var emma = await CreateUserAsync(
                userManager,
                "skillswap-demo-emma",
                "emma@demo.skillswap.test",
                "Emma Wilson",
                "Graphic designer and creative professional.",
                password);

            var daniel = await CreateUserAsync(
                userManager,
                "skillswap-demo-daniel",
                "daniel@demo.skillswap.test",
                "Daniel Brown",
                "Language enthusiast, musician and home cook.",
                password);

            var sophia = await CreateUserAsync(
                userManager,
                "skillswap-demo-sophia",
                "sophia@demo.skillswap.test",
                "Sophia Taylor",
                "Fitness enthusiast and digital marketing specialist.",
                password);

            // Programming skills.
            await AddSkillAsync(
                dbContext, alex,
                "C# Programming Fundamentals",
                "Learn the fundamentals of C# including variables, loops, methods and object-oriented programming.",
                "Programming",
                SkillLevel.Beginner, 5, 60);

            await AddSkillAsync(
                dbContext, alex,
                "ASP.NET Core MVC Development",
                "Build modern web applications using ASP.NET Core MVC, Razor Views and Entity Framework Core.",
                "Programming",
                SkillLevel.Intermediate, 8, 90);

            await AddSkillAsync(
                dbContext, alex,
                "SQL and Database Design",
                "Learn relational database design, SQL queries, joins and database normalization.",
                "Programming",
                SkillLevel.Beginner, 4, 60);

            // Design and photography skills.
            await AddSkillAsync(
                dbContext, emma,
                "Graphic Design with Canva",
                "Create professional social media graphics, presentations and visual content using Canva.",
                "Design",
                SkillLevel.Beginner, 3, 45);

            await AddSkillAsync(
                dbContext, emma,
                "UI/UX Design with Figma",
                "Learn user interface design, wireframing, prototyping and usability principles with Figma.",
                "Design",
                SkillLevel.Intermediate, 7, 90);

            await AddSkillAsync(
                dbContext, emma,
                "Digital Photography Basics",
                "Understand composition, lighting, camera settings and essential photography techniques.",
                "Photography",
                SkillLevel.Beginner, 4, 60);

            // Languages, music and cooking.
            await AddSkillAsync(
                dbContext, daniel,
                "English Conversation Practice",
                "Improve your spoken English through practical conversations and vocabulary exercises.",
                "Languages",
                SkillLevel.AllLevels, 3, 45);

            await AddSkillAsync(
                dbContext, daniel,
                "Beginner Guitar Lessons",
                "Learn basic guitar chords, strumming patterns and how to play your first songs.",
                "Music",
                SkillLevel.Beginner, 4, 60);

            await AddSkillAsync(
                dbContext, daniel,
                "Italian Cooking Essentials",
                "Discover traditional Italian recipes and learn how to prepare delicious homemade meals.",
                "Cooking",
                SkillLevel.Beginner, 5, 90);

            // Fitness and business skills.
            await AddSkillAsync(
                dbContext, sophia,
                "Personal Fitness Training",
                "Learn proper exercise techniques and how to structure an effective workout routine.",
                "Health & Fitness",
                SkillLevel.AllLevels, 5, 60);

            await AddSkillAsync(
                dbContext, sophia,
                "Social Media Marketing",
                "Develop effective social media strategies, content plans and audience engagement techniques.",
                "Marketing",
                SkillLevel.Intermediate, 6, 60);

            await AddSkillAsync(
                dbContext, sophia,
                "Public Speaking and Communication",
                "Build confidence in public speaking and improve your communication and presentation skills.",
                "Personal Development",
                SkillLevel.AllLevels, 4, 45);

            await dbContext.SaveChangesAsync();

            await transaction.CommitAsync();
        }

        private static async Task<ApplicationUser> CreateUserAsync(
            UserManager<ApplicationUser> userManager,
            string id,
            string email,
            string fullName,
            string bio,
            string password)
        {
            var existingUser =
                await userManager.FindByIdAsync(id);

            if (existingUser != null)
            {
                if (!string.Equals(
                        existingUser.Email,
                        email,
                        StringComparison.OrdinalIgnoreCase) ||
                    !await userManager.IsInRoleAsync(
                        existingUser, UserRoleName) ||
                    await userManager.IsInRoleAsync(
                        existingUser, AdministratorRoleName))
                {
                    throw new InvalidOperationException(
                        "Demo user identity conflict.");
                }

                return existingUser;
            }

            if (await userManager.FindByEmailAsync(email) != null)
            {
                throw new InvalidOperationException(
                    $"Demo email '{email}' is already in use.");
            }

            var user = new ApplicationUser
            {
                Id = id,
                UserName = email,
                Email = email,
                EmailConfirmed = true,
                FullName = fullName,
                Bio = bio,
                CreditBalance = InitialCreditBalance,
                CreatedAt = DateTime.UtcNow
            };

            user.Transactions.Add(new CreditTransaction
            {
                UserId = user.Id,
                User = user,
                Amount = InitialCreditBalance,
                Type = TransactionType.InitialBonus,
                CreatedAt = DateTime.UtcNow
            });

            var result = await userManager.CreateAsync(
                user, password);

            EnsureSucceeded(result);

            result = await userManager.AddToRoleAsync(
                user, UserRoleName);

            EnsureSucceeded(result);

            return user;
        }

        private static async Task AddSkillAsync(
            ApplicationDbContext dbContext,
            ApplicationUser owner,
            string title,
            string description,
            string categoryName,
            SkillLevel level,
            int creditCost,
            int durationMinutes)
        {
            bool exists = await dbContext.Skills.AnyAsync(
                s => s.Title == title &&
                     s.OwnerId == owner.Id);

            if (exists)
            {
                return;
            }

            var category = await dbContext.Categories
                .SingleAsync(c => c.Name == categoryName);

            var skill = new Skill
            {
                Title = title,
                Description = description,
                CategoryId = category.Id,
                OwnerId = owner.Id,
                Level = level,
                CreditCost = creditCost,
                DurationMinutes = durationMinutes,
                IsActive = true,
                CreatedAt = DateTime.UtcNow
            };

            await dbContext.Skills.AddAsync(skill);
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
