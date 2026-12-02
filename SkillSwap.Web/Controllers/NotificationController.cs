
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

using SkillSwap.Services.Interfaces;

using static SkillSwap.Common.ApplicationConstants;

namespace SkillSwap.Web.Controllers
{
    [Authorize(Policy = UserPolicyName)]
    public class NotificationController : Controller
    {
        private readonly INotificationService notificationService;

        public NotificationController(
            INotificationService notificationService)
        {
            this.notificationService = notificationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await notificationService
                .GetMyNotificationsAsync(GetUserId());

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> MarkAsRead(int id)
        {
            bool result = await notificationService
                .MarkAsReadAsync(id, GetUserId());

            if (!result)
            {
                TempData["ErrorMessage"] =
                    "Notification is unavailable or already read.";
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> MarkAllAsRead()
        {
            int count = await notificationService
                .MarkAllAsReadAsync(GetUserId());

            TempData["SuccessMessage"] = count > 0
                ? $"{count} notifications marked as read."
                : "You have no unread notifications.";

            return RedirectToAction(nameof(Index));
        }

        private string GetUserId()
        {
            return User.FindFirstValue(
                ClaimTypes.NameIdentifier)!;
        }
    }
}
