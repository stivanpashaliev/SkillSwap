
using Microsoft.EntityFrameworkCore;

using SkillSwap.Data;
using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;

namespace SkillSwap.Tests.Helpers
{
    public static class SqlServerTestDbContextFactory
    {
        public const string OwnerId = "owner-1";
        public const string LearnerId = "learner-1";

        public static async Task<ApplicationDbContext> CreateAsync()
        {
            string databaseName =
                $"SkillSwap_IntegrationTests_{Guid.NewGuid():N}";

            string connectionString =
                $@"Server=(localdb)\MSSQLLocalDB;" +
                $"Database={databaseName};" +
                "Trusted_Connection=True;" +
                "TrustServerCertificate=True;" +
                "MultipleActiveResultSets=True;";

            var dbContext = CreateContext(connectionString);

            try
            {
                await dbContext.Database.MigrateAsync();
                await SeedAsync(dbContext);

                return dbContext;
            }
            catch
            {
                try
                {
                    await dbContext.Database.EnsureDeletedAsync();
                }
                finally
                {
                    await dbContext.DisposeAsync();
                }

                throw;
            }
        }

        public static ApplicationDbContext CreateContext(
            string connectionString)
        {
            var options =
                new DbContextOptionsBuilder<ApplicationDbContext>()
                    .UseSqlServer(connectionString)
                    .Options;

            return new ApplicationDbContext(options);
        }

        public static async Task DeleteAsync(
            ApplicationDbContext dbContext)
        {
            string databaseName =
                dbContext.Database.GetDbConnection().Database;

            if (!databaseName.StartsWith(
                "SkillSwap_IntegrationTests_",
                StringComparison.Ordinal))
            {
                throw new InvalidOperationException(
                    "Only integration test databases can be deleted.");
            }

            try
            {
                await dbContext.Database.EnsureDeletedAsync();
            }
            finally
            {
                await dbContext.DisposeAsync();
            }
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

            var category = new Category
            {
                Name = "Programming"
            };

            var skill = new Skill
            {
                Title = "Python Programming",
                Description =
                    "Learn the fundamentals of Python programming.",
                Category = category,
                OwnerId = OwnerId,
                Level = SkillLevel.Beginner,
                CreditCost = 5,
                DurationMinutes = 60,
                IsActive = true
            };

            dbContext.Skills.Add(skill);

            await dbContext.SaveChangesAsync();

            dbContext.ChangeTracker.Clear();
        }
    }
}
