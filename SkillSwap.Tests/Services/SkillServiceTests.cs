using System.ComponentModel.DataAnnotations;

using SkillSwap.Data;
using SkillSwap.Services.Implementations;
using SkillSwap.Tests.Helpers;
using SkillSwap.Web.ViewModels.Skill;

namespace SkillSwap.Tests.Services
{
    [TestFixture]
    public class SkillServiceTests
    {
        private ApplicationDbContext dbContext = null!;
        private SkillService service = null!;

        [SetUp]
        public async Task SetUp()
        {
            dbContext = await TestDbContextFactory.CreateAsync();
            service = new SkillService(dbContext);
        }

        [TearDown]
        public async Task TearDown()
        {
            await dbContext.DisposeAsync();
        }

        private static SkillFormModel ValidModel()
        {
            return new SkillFormModel
            {
                Title = "Java Programming",
                Description = "Learn Java programming from scratch.",
                Level = 0,
                CreditCost = 5,
                DurationMinutes = 60,
                CategoryId = 1
            };
        }

        [Test]
        public async Task GetAllAsync_ReturnsOnlyActiveSkills()
        {
            var result = await service.GetAllAsync(
                new SkillQueryModel());

            Assert.That(result.TotalSkillsCount, Is.EqualTo(2));
            Assert.That(result.Skills.All(s => s.IsActive), Is.True);
        }

        [Test]
        public async Task GetAllAsync_FiltersBySearchTerm()
        {
            var result = await service.GetAllAsync(
                new SkillQueryModel
                {
                    SearchTerm = "Python"
                });

            Assert.That(result.TotalSkillsCount, Is.EqualTo(1));
            Assert.That(result.Skills.Single().Id, Is.EqualTo(1));
        }

        [Test]
        public async Task GetAllAsync_FiltersByCategory()
        {
            var result = await service.GetAllAsync(
                new SkillQueryModel
                {
                    CategoryId = 2
                });

            Assert.That(result.TotalSkillsCount, Is.EqualTo(1));
            Assert.That(result.Skills.Single().Id, Is.EqualTo(2));
        }

        [Test]
        public async Task GetAllAsync_FiltersByLevel()
        {
            var result = await service.GetAllAsync(
                new SkillQueryModel
                {
                    Level = 2
                });

            Assert.That(result.TotalSkillsCount, Is.EqualTo(1));
            Assert.That(result.Skills.Single().Id, Is.EqualTo(2));
        }

        [Test]
        public async Task GetAllAsync_PaginatesResults()
        {
            var result = await service.GetAllAsync(
                new SkillQueryModel
                {
                    CurrentPage = 1,
                    SkillsPerPage = 1
                });

            Assert.That(result.TotalSkillsCount, Is.EqualTo(2));
            Assert.That(result.Skills.Count(), Is.EqualTo(1));
        }

        [Test]
        public async Task GetAllAsync_ClampsPageAboveLastPage()
        {
            var result = await service.GetAllAsync(
                new SkillQueryModel
                {
                    CurrentPage = 100,
                    SkillsPerPage = 1
                });

            Assert.That(result.CurrentPage, Is.EqualTo(2));
        }

        [Test]
        public void GetAllAsync_InvalidLevel_ThrowsException()
        {
            Assert.ThrowsAsync<ValidationException>(
                async () => await service.GetAllAsync(
                    new SkillQueryModel { Level = 99 }));
        }

        [Test]
        public async Task GetByIdAsync_ReturnsActiveSkill()
        {
            var result = await service.GetByIdAsync(1);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Title,
                Is.EqualTo("Python Programming"));
        }

        [TestCase(3)]
        [TestCase(999)]
        public async Task GetByIdAsync_UnavailableSkill_ReturnsNull(
            int id)
        {
            Assert.That(
                await service.GetByIdAsync(id),
                Is.Null);
        }

        [Test]
        public async Task GetMySkillsAsync_IncludesInactiveSkills()
        {
            var result = await service.GetMySkillsAsync(
                TestDbContextFactory.OwnerId);

            Assert.That(result.Count(), Is.EqualTo(3));
        }

        [Test]
        public async Task GetMySkillsAsync_OtherUser_ReturnsEmpty()
        {
            var result = await service.GetMySkillsAsync(
                TestDbContextFactory.LearnerId);

            Assert.That(result, Is.Empty);
        }

        [Test]
        public async Task GetCategoriesAsync_ReturnsCategories()
        {
            var result = await service.GetCategoriesAsync();

            Assert.That(result.Count(), Is.EqualTo(2));
        }

        [Test]
        public async Task GetForEditAsync_Owner_ReturnsModel()
        {
            var result = await service.GetForEditAsync(
                1, TestDbContextFactory.OwnerId);

            Assert.That(result, Is.Not.Null);
            Assert.That(result!.Categories.Count(), Is.EqualTo(2));
        }

        [Test]
        public async Task GetForEditAsync_NotOwner_ReturnsNull()
        {
            var result = await service.GetForEditAsync(
                1, TestDbContextFactory.LearnerId);

            Assert.That(result, Is.Null);
        }

        [Test]
        public async Task CreateAsync_ValidModel_CreatesSkill()
        {
            int id = await service.CreateAsync(
                ValidModel(),
                TestDbContextFactory.OwnerId);

            var skill = await dbContext.Skills.FindAsync(id);

            Assert.That(skill, Is.Not.Null);
            Assert.That(skill!.Title,
                Is.EqualTo("Java Programming"));
            Assert.That(skill.IsActive, Is.True);
        }

        [Test]
        public async Task CreateAsync_TrimsTitle()
        {
            var model = ValidModel();
            model.Title = "  Java Programming  ";

            int id = await service.CreateAsync(
                model, TestDbContextFactory.OwnerId);

            var skill = await dbContext.Skills.FindAsync(id);

            Assert.That(skill!.Title,
                Is.EqualTo("Java Programming"));
        }

        [Test]
        public void CreateAsync_InvalidCategory_ThrowsException()
        {
            var model = ValidModel();
            model.CategoryId = 999;

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    model, TestDbContextFactory.OwnerId));
        }

        [Test]
        public void CreateAsync_InvalidTitle_ThrowsException()
        {
            var model = ValidModel();
            model.Title = "abc";

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    model, TestDbContextFactory.OwnerId));
        }

        [TestCase(0)]
        [TestCase(101)]
        public void CreateAsync_InvalidCreditCost_ThrowsException(
            int creditCost)
        {
            var model = ValidModel();
            model.CreditCost = creditCost;

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    model, TestDbContextFactory.OwnerId));
        }

        [TestCase(0)]
        [TestCase(481)]
        public void CreateAsync_InvalidDuration_ThrowsException(
            int duration)
        {
            var model = ValidModel();
            model.DurationMinutes = duration;

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    model, TestDbContextFactory.OwnerId));
        }

        [Test]
        public void CreateAsync_UnknownUser_ThrowsException()
        {
            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await service.CreateAsync(
                    ValidModel(), "unknown-user"));
        }

        [Test]
        public async Task EditAsync_Owner_UpdatesSkill()
        {
            var result = await service.EditAsync(
                1, ValidModel(),
                TestDbContextFactory.OwnerId);

            var skill = await dbContext.Skills.FindAsync(1);

            Assert.That(result, Is.True);
            Assert.That(skill!.Title,
                Is.EqualTo("Java Programming"));
        }

        [Test]
        public async Task EditAsync_NotOwner_ReturnsFalse()
        {
            var result = await service.EditAsync(
                1, ValidModel(),
                TestDbContextFactory.LearnerId);

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task DeactivateAsync_Owner_DeactivatesSkill()
        {
            var result = await service.DeactivateAsync(
                1, TestDbContextFactory.OwnerId);

            var skill = await dbContext.Skills.FindAsync(1);

            Assert.That(result, Is.True);
            Assert.That(skill!.IsActive, Is.False);
        }

        [Test]
        public async Task DeactivateAsync_NotOwner_ReturnsFalse()
        {
            var result = await service.DeactivateAsync(
                1, TestDbContextFactory.LearnerId);

            Assert.That(result, Is.False);
        }

        [TestCase(1, true)]
        [TestCase(3, false)]
        [TestCase(999, false)]
        public async Task ExistsAsync_ReturnsExpectedResult(
            int id, bool expected)
        {
            Assert.That(
                await service.ExistsAsync(id),
                Is.EqualTo(expected));
        }

        [Test]
        public async Task IsOwnerAsync_ReturnsExpectedResult()
        {
            Assert.That(await service.IsOwnerAsync(
                1, TestDbContextFactory.OwnerId), Is.True);

            Assert.That(await service.IsOwnerAsync(
                1, TestDbContextFactory.LearnerId), Is.False);
        }
    }
}