using SkillSwap.Data;
using SkillSwap.Services.Implementations;
using SkillSwap.Tests.Helpers;

namespace SkillSwap.Tests.Services
{
    [TestFixture]
    public class FavoriteServiceTests
    {
        private ApplicationDbContext dbContext = null!;
        private FavoriteService service = null!;

        [SetUp]
        public async Task SetUp()
        {
            dbContext = await TestDbContextFactory.CreateAsync();
            service = new FavoriteService(dbContext);
        }

        [TearDown]
        public async Task TearDown()
        {
            await dbContext.DisposeAsync();
        }

        [Test]
        public async Task AddAsync_ValidSkill_ReturnsTrue()
        {
            var result = await service.AddAsync(
                1, TestDbContextFactory.LearnerId);

            Assert.That(result, Is.True);

            Assert.That(await service.IsFavoriteAsync(
                1, TestDbContextFactory.LearnerId), Is.True);
        }

        [Test]
        public async Task AddAsync_Duplicate_ReturnsFalse()
        {
            await service.AddAsync(
                1, TestDbContextFactory.LearnerId);

            var result = await service.AddAsync(
                1, TestDbContextFactory.LearnerId);

            Assert.That(result, Is.False);

            Assert.That(await service.GetCountAsync(
                TestDbContextFactory.LearnerId), Is.EqualTo(1));
        }

        [Test]
        public async Task AddAsync_OwnSkill_ReturnsFalse()
        {
            var result = await service.AddAsync(
                1, TestDbContextFactory.OwnerId);

            Assert.That(result, Is.False);
        }

        [TestCase(3)]
        [TestCase(999)]
        public async Task AddAsync_UnavailableSkill_ReturnsFalse(
            int skillId)
        {
            var result = await service.AddAsync(
                skillId, TestDbContextFactory.LearnerId);

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task AddAsync_UnknownUser_ReturnsFalse()
        {
            var result = await service.AddAsync(
                1, "unknown-user");

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task RemoveAsync_ExistingFavorite_ReturnsTrue()
        {
            await service.AddAsync(
                1, TestDbContextFactory.LearnerId);

            var result = await service.RemoveAsync(
                1, TestDbContextFactory.LearnerId);

            Assert.That(result, Is.True);

            Assert.That(await service.IsFavoriteAsync(
                1, TestDbContextFactory.LearnerId), Is.False);
        }

        [Test]
        public async Task RemoveAsync_MissingFavorite_ReturnsFalse()
        {
            var result = await service.RemoveAsync(
                1, TestDbContextFactory.LearnerId);

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task RemoveAsync_OtherUsersFavorite_ReturnsFalse()
        {
            await service.AddAsync(
                1, TestDbContextFactory.LearnerId);

            var result = await service.RemoveAsync(
                1, TestDbContextFactory.OwnerId);

            Assert.That(result, Is.False);

            Assert.That(await service.IsFavoriteAsync(
                1, TestDbContextFactory.LearnerId), Is.True);
        }

        [Test]
        public async Task GetMyFavoritesAsync_ReturnsUserFavorites()
        {
            await service.AddAsync(
                1, TestDbContextFactory.LearnerId);

            await service.AddAsync(
                2, TestDbContextFactory.LearnerId);

            var result = await service.GetMyFavoritesAsync(
                TestDbContextFactory.LearnerId);

            Assert.That(result.Count(), Is.EqualTo(2));
        }

        [Test]
        public async Task GetMyFavoritesAsync_ExcludesInactiveSkills()
        {
            await service.AddAsync(
                1, TestDbContextFactory.LearnerId);

            var skill = await dbContext.Skills.FindAsync(1);

            skill!.IsActive = false;
            await dbContext.SaveChangesAsync();

            var result = await service.GetMyFavoritesAsync(
                TestDbContextFactory.LearnerId);

            Assert.That(result, Is.Empty);

            Assert.That(await service.GetCountAsync(
                TestDbContextFactory.LearnerId), Is.Zero);

            Assert.That(await service.IsFavoriteAsync(
                1, TestDbContextFactory.LearnerId), Is.False);
        }

        [Test]
        public async Task GetCountAsync_ReturnsCorrectCount()
        {
            await service.AddAsync(
                1, TestDbContextFactory.LearnerId);

            await service.AddAsync(
                2, TestDbContextFactory.LearnerId);

            Assert.That(await service.GetCountAsync(
                TestDbContextFactory.LearnerId), Is.EqualTo(2));

            Assert.That(await service.GetCountAsync(
                TestDbContextFactory.OwnerId), Is.Zero);
        }
    }
}