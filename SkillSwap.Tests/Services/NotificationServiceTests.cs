
using Microsoft.EntityFrameworkCore;
using System.ComponentModel.DataAnnotations;

using SkillSwap.Data;
using SkillSwap.Services.Implementations;
using SkillSwap.Tests.Helpers;

namespace SkillSwap.Tests.Services
{
    [TestFixture]
    public class NotificationServiceTests
    {
        private ApplicationDbContext dbContext = null!;
        private NotificationService service = null!;

        private const string OwnerId =
            TestDbContextFactory.OwnerId;

        private const string LearnerId =
            TestDbContextFactory.LearnerId;

        [SetUp]
        public async Task SetUp()
        {
            dbContext = await TestDbContextFactory.CreateAsync();
            service = new NotificationService(dbContext);
        }

        [TearDown]
        public async Task TearDown()
        {
            await dbContext.DisposeAsync();
        }

        private async Task<int> CreateNotificationAsync(
            string userId = LearnerId,
            string message = "Test notification")
        {
            await service.CreateAsync(userId, message);

            return await dbContext.Notifications
                .Where(n => n.UserId == userId)
                .OrderByDescending(n => n.Id)
                .Select(n => n.Id)
                .FirstAsync();
        }

        [Test]
        public async Task CreateAsync_ValidNotification_CreatesNotification()
        {
            await service.CreateAsync(
                LearnerId, "New booking received");

            var notification =
                await dbContext.Notifications.SingleAsync();

            Assert.That(notification.UserId, Is.EqualTo(LearnerId));
            Assert.That(notification.Message,
                Is.EqualTo("New booking received"));
            Assert.That(notification.IsRead, Is.False);
        }

        [Test]
        public async Task CreateAsync_TrimsMessage()
        {
            await service.CreateAsync(
                LearnerId, "  Test message  ");

            var notification =
                await dbContext.Notifications.SingleAsync();

            Assert.That(notification.Message,
                Is.EqualTo("Test message"));
        }

        [TestCase(null)]
        [TestCase("")]
        [TestCase("   ")]
        public async Task CreateAsync_EmptyMessage_ThrowsException(
            string? message)
        {
            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    LearnerId, message!));

            Assert.That(
                await dbContext.Notifications.CountAsync(),
                Is.Zero);
        }

        [Test]
        public async Task CreateAsync_TooLongMessage_ThrowsException()
        {
            string message = new string('a', 501);

            Assert.ThrowsAsync<ValidationException>(
                async () => await service.CreateAsync(
                    LearnerId, message));

            Assert.That(
                await dbContext.Notifications.CountAsync(),
                Is.Zero);
        }

        [Test]
        public async Task CreateAsync_MaximumLengthMessage_Succeeds()
        {
            string message = new string('a', 500);

            await service.CreateAsync(LearnerId, message);

            var notification =
                await dbContext.Notifications.SingleAsync();

            Assert.That(notification.Message.Length,
                Is.EqualTo(500));
        }

        [Test]
        public async Task CreateAsync_UnknownUser_ThrowsException()
        {
            Assert.ThrowsAsync<InvalidOperationException>(
                async () => await service.CreateAsync(
                    "unknown-user", "Test message"));

            Assert.That(
                await dbContext.Notifications.CountAsync(),
                Is.Zero);
        }

        [Test]
        public async Task GetMyNotificationsAsync_ReturnsOnlyOwnNotifications()
        {
            await service.CreateAsync(
                LearnerId, "Learner notification 1");

            await service.CreateAsync(
                LearnerId, "Learner notification 2");

            await service.CreateAsync(
                OwnerId, "Owner notification");

            var notifications =
                await service.GetMyNotificationsAsync(LearnerId);

            Assert.That(notifications.Count(), Is.EqualTo(2));

            Assert.That(
                notifications.All(n =>
                    n.Message.StartsWith("Learner")),
                Is.True);
        }

        [Test]
        public async Task GetMyNotificationsAsync_ReturnsEmptyCollection()
        {
            var notifications =
                await service.GetMyNotificationsAsync(LearnerId);

            Assert.That(notifications, Is.Empty);
        }

        [Test]
        public async Task GetMyNotificationsAsync_OrdersNewestFirst()
        {
            int firstId = await CreateNotificationAsync(
                LearnerId, "First message");

            int secondId = await CreateNotificationAsync(
                LearnerId, "Second message");

            var first = await dbContext.Notifications.FindAsync(firstId);
            var second = await dbContext.Notifications.FindAsync(secondId);

            first!.CreatedAt = DateTime.UtcNow.AddDays(-2);
            second!.CreatedAt = DateTime.UtcNow.AddDays(-1);

            await dbContext.SaveChangesAsync();

            var notifications =
                (await service.GetMyNotificationsAsync(LearnerId))
                .ToList();

            Assert.That(notifications[0].Id, Is.EqualTo(secondId));
            Assert.That(notifications[1].Id, Is.EqualTo(firstId));
        }

        [Test]
        public async Task GetUnreadCountAsync_ReturnsCorrectCount()
        {
            await CreateNotificationAsync();
            await CreateNotificationAsync();

            await CreateNotificationAsync(
                OwnerId, "Owner notification");

            int count =
                await service.GetUnreadCountAsync(LearnerId);

            Assert.That(count, Is.EqualTo(2));
        }

        [Test]
        public async Task GetUnreadCountAsync_ExcludesReadNotifications()
        {
            int id = await CreateNotificationAsync();

            await CreateNotificationAsync();

            await service.MarkAsReadAsync(id, LearnerId);

            int count =
                await service.GetUnreadCountAsync(LearnerId);

            Assert.That(count, Is.EqualTo(1));
        }

        [Test]
        public async Task GetUnreadCountAsync_NoNotifications_ReturnsZero()
        {
            int count =
                await service.GetUnreadCountAsync(LearnerId);

            Assert.That(count, Is.Zero);
        }

        [Test]
        public async Task MarkAsReadAsync_OwnNotification_ReturnsTrue()
        {
            int id = await CreateNotificationAsync();

            bool result =
                await service.MarkAsReadAsync(id, LearnerId);

            Assert.That(result, Is.True);

            var notification = await dbContext.Notifications
                .AsNoTracking()
                .SingleAsync(n => n.Id == id);

            Assert.That(notification.IsRead, Is.True);

            Assert.That(
                await service.GetUnreadCountAsync(LearnerId),
                Is.Zero);
        }

        [Test]
        public async Task MarkAsReadAsync_OtherUsersNotification_ReturnsFalse()
        {
            int id = await CreateNotificationAsync(
                OwnerId, "Private notification");

            bool result =
                await service.MarkAsReadAsync(id, LearnerId);

            Assert.That(result, Is.False);

            var notification = await dbContext.Notifications
                .AsNoTracking()
                .SingleAsync(n => n.Id == id);

            Assert.That(notification.IsRead, Is.False);
        }

        [Test]
        public async Task MarkAsReadAsync_MissingNotification_ReturnsFalse()
        {
            bool result =
                await service.MarkAsReadAsync(999, LearnerId);

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task MarkAsReadAsync_AlreadyRead_ReturnsFalse()
        {
            int id = await CreateNotificationAsync();

            await service.MarkAsReadAsync(id, LearnerId);

            bool result =
                await service.MarkAsReadAsync(id, LearnerId);

            Assert.That(result, Is.False);
        }

        [Test]
        public async Task MarkAllAsReadAsync_MarksOnlyOwnNotifications()
        {
            await CreateNotificationAsync();
            await CreateNotificationAsync();
            await CreateNotificationAsync();

            await CreateNotificationAsync(
                OwnerId, "Owner notification");

            int affectedRows =
                await service.MarkAllAsReadAsync(LearnerId);

            Assert.That(affectedRows, Is.EqualTo(3));

            Assert.That(
                await service.GetUnreadCountAsync(LearnerId),
                Is.Zero);

            Assert.That(
                await service.GetUnreadCountAsync(OwnerId),
                Is.EqualTo(1));
        }

        [Test]
        public async Task MarkAllAsReadAsync_IgnoresAlreadyReadNotifications()
        {
            int id = await CreateNotificationAsync();

            await CreateNotificationAsync();

            await service.MarkAsReadAsync(id, LearnerId);

            int affectedRows =
                await service.MarkAllAsReadAsync(LearnerId);

            Assert.That(affectedRows, Is.EqualTo(1));

            Assert.That(
                await service.GetUnreadCountAsync(LearnerId),
                Is.Zero);
        }

        [Test]
        public async Task MarkAllAsReadAsync_NoNotifications_ReturnsZero()
        {
            int affectedRows =
                await service.MarkAllAsReadAsync(LearnerId);

            Assert.That(affectedRows, Is.Zero);
        }

        [Test]
        public async Task MarkAllAsReadAsync_CalledTwice_ReturnsZero()
        {
            await CreateNotificationAsync();

            await service.MarkAllAsReadAsync(LearnerId);

            int affectedRows =
                await service.MarkAllAsReadAsync(LearnerId);

            Assert.That(affectedRows, Is.Zero);
        }
    }
}
