using System.ComponentModel.DataAnnotations;

using SkillSwap.Data;
using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;
using SkillSwap.Services.Implementations;
using SkillSwap.Tests.Helpers;
using SkillSwap.Web.ViewModels.Admin;

namespace SkillSwap.Tests.Services
{
    [TestFixture]
    public class AdminModerationServiceTests
    {
        private ApplicationDbContext dbContext = null!;
        private AdminModerationService service = null!;

        [SetUp]
        public async Task SetUp()
        {
            dbContext = await TestDbContextFactory.CreateAsync();

            service = new AdminModerationService(dbContext);
        }

        [TearDown]
        public async Task TearDown()
        {
            await dbContext.DisposeAsync();
        }

        [Test]
        public async Task GetCategoriesAsync_ReturnsCorrectStatistics()
        {
            var result = await service.GetCategoriesAsync();

            var programming = result.Single(c => c.Id == 1);

            Assert.That(result.Count(), Is.EqualTo(2));
            Assert.That(programming.TotalSkills, Is.EqualTo(2));
            Assert.That(programming.ActiveSkills, Is.EqualTo(1));
        }

        [Test]
        public async Task GetCategoryForEditAsync_ReturnsCategory()
        {
            var result = await service.GetCategoryForEditAsync(1);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Name, Is.EqualTo("Programming"));
        }

        [Test]
        public async Task GetCategoryForEditAsync_Missing_ReturnsNull()
        {
            var result = await service.GetCategoryForEditAsync(999);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task CreateCategoryAsync_ValidModel_CreatesCategory()
        {
            int id = await service.CreateCategoryAsync(
                new CategoryFormModel
                {
                    Name = "Music",
                    Description = "Music lessons"
                });

            var category = await dbContext.Categories.FindAsync(id);

            Assert.That(category, Is.Not.Null);
            Assert.That(category!.Name, Is.EqualTo("Music"));
        }

        [Test]
        public async Task CreateCategoryAsync_NormalizesInput()
        {
            int id = await service.CreateCategoryAsync(
                new CategoryFormModel
                {
                    Name = "  Music  ",
                    Description = "   "
                });

            var category = await dbContext.Categories.FindAsync(id);

            Assert.That(category!.Name, Is.EqualTo("Music"));
            Assert.That(category.Description, Is.Null);
        }

        [TestCase("Programming")]
        [TestCase("programming")]
        [TestCase("  Programming  ")]
        public void CreateCategoryAsync_Duplicate_ThrowsException(
            string name)
        {
            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateCategoryAsync(
                    new CategoryFormModel
                    {
                        Name = name
                    }));
        }

        [Test]
        public void CreateCategoryAsync_EmptyName_ThrowsException()
        {
            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateCategoryAsync(
                    new CategoryFormModel
                    {
                        Name = "   "
                    }));
        }

        [Test]
        public async Task EditCategoryAsync_ValidModel_UpdatesCategory()
        {
            bool result = await service.EditCategoryAsync(
                1,
                new CategoryFormModel
                {
                    Name = "Software Development",
                    Description = "Software engineering skills"
                });

            var category = await dbContext.Categories.FindAsync(1);

            Assert.That(result, Is.True);

            Assert.That(category!.Name,
                Is.EqualTo("Software Development"));
        }

        [Test]
        public void EditCategoryAsync_DuplicateName_ThrowsException()
        {
            Assert.ThrowsAsync<ValidationException>(
                async () => await service.EditCategoryAsync(
                    1,
                    new CategoryFormModel
                    {
                        Name = "Design"
                    }));
        }

        [Test]
        public async Task EditCategoryAsync_MissingCategory_ReturnsFalse()
        {
            bool result = await service.EditCategoryAsync(
                999,
                new CategoryFormModel
                {
                    Name = "Music"
                });

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task GetSkillsAsync_IncludesInactiveSkills()
        {
            var result = await service.GetSkillsAsync();

            Assert.That(result.Count(), Is.EqualTo(3));
            Assert.That(result.Any(s => !s.IsActive), Is.True);
        }

        [Test]
        public async Task SetSkillStatusAsync_DeactivatesSkill()
        {
            bool result = await service.SetSkillStatusAsync(
                1, false);

            var skill = await dbContext.Skills.FindAsync(1);

            Assert.That(result, Is.True);
            Assert.That(skill!.IsActive, Is.False);
        }

        [Test]
        public async Task SetSkillStatusAsync_ReactivatesSkill()
        {
            bool result = await service.SetSkillStatusAsync(
                3, true);

            var skill = await dbContext.Skills.FindAsync(3);

            Assert.That(result, Is.True);
            Assert.That(skill!.IsActive, Is.True);
        }

        [Test]
        public async Task SetSkillStatusAsync_SameStatus_ReturnsTrue()
        {
            bool result = await service.SetSkillStatusAsync(
                1, true);

            Assert.That(result, Is.True);
        }

        [Test]
        public async Task SetSkillStatusAsync_MissingSkill_ReturnsFalse()
        {
            bool result = await service.SetSkillStatusAsync(
                999, false);

            Assert.That(result, Is.False);
        }

        [TestCase(BookingStatus.Pending)]
        [TestCase(BookingStatus.Confirmed)]
        public async Task SetSkillStatusAsync_UnfinishedBooking_ThrowsException(
            BookingStatus status)
        {
            dbContext.Bookings.Add(new Booking
            {
                SkillId = 1,
                LearnerId = TestDbContextFactory.LearnerId,
                ScheduledAt = DateTime.UtcNow.AddDays(1),
                Status = status,
                CreditCost = 5,
                DurationMinutes = 60
            });

            await dbContext.SaveChangesAsync();

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.SetSkillStatusAsync(
                    1, false));

            var skill = await dbContext.Skills.FindAsync(1);

            Assert.That(skill!.IsActive, Is.True);
        }
    }
}