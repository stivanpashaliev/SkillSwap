using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;

using SkillSwap.Data;
using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;

namespace SkillSwap.Tests.Helpers
{
    public static class TestDbContextFactory
    {
        public const string OwnerId = "owner-1";
        public const string LearnerId = "learner-1";

        public static async Task<ApplicationDbContext> CreateAsync()
        {
            var connection = new SqliteConnection(
                "Data Source=:memory:");

            await connection.OpenAsync();

            // Support SQL Server LEN check constraints.
            connection.CreateFunction<string, int>(
                "LEN",
                value => value.TrimEnd(' ').Length,
                isDeterministic: true);

            var options =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseSqlite(connection, contextOwnsConnection: true)
                    .Options;

            var dbContext = new ApplicationDbContext(options);

            await dbContext.Database.EnsureCreatedAsync();

            await SeedAsync(dbContext);

            return dbContext;
        }

        private static async Task SeedAsync(
            ApplicationDbContext dbContext)
        {
            dbContext.Users.AddRange(
                new ApplicationUser
                {
                    Id = OwnerId,
                    FullName = "Test Owner",
                    UserName = "owner@test.com",
                    Email = "owner@test.com",
                    CreditBalance = 20
                },
                new ApplicationUser
                {
                    Id = LearnerId,
                    FullName = "Test Learner",
                    UserName = "learner@test.com",
                    Email = "learner@test.com",
                    CreditBalance = 20
                });

            dbContext.Categories.AddRange(
                new Category
                {
                    Id = 1,
                    Name = "Programming"
                },
                new Category
                {
                    Id = 2,
                    Name = "Design"
                });

            dbContext.Skills.AddRange(
                new Skill
                {
                    Id = 1,
                    Title = "Python Programming",
                    Description = "Learn the fundamentals of Python.",
                    CategoryId = 1,
                    OwnerId = OwnerId,
                    Level = SkillLevel.Beginner,
                    CreditCost = 5,
                    DurationMinutes = 60,
                    IsActive = true
                },
                new Skill
                {
                    Id = 2,
                    Title = "Advanced Graphic Design",
                    Description = "Learn advanced graphic design techniques.",
                    CategoryId = 2,
                    OwnerId = OwnerId,
                    Level = SkillLevel.Advanced,
                    CreditCost = 10,
                    DurationMinutes = 90,
                    IsActive = true
                },
                new Skill
                {
                    Id = 3,
                    Title = "Archived Programming Skill",
                    Description = "This skill is currently unavailable.",
                    CategoryId = 1,
                    OwnerId = OwnerId,
                    Level = SkillLevel.Beginner,
                    CreditCost = 5,
                    DurationMinutes = 60,
                    IsActive = false
                });

            await dbContext.SaveChangesAsync();

            dbContext.ChangeTracker.Clear();
        }
    }
}