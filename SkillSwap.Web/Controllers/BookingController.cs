
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

using SkillSwap.Services.Interfaces;
using SkillSwap.Web.ViewModels.Booking;

using static SkillSwap.Common.ApplicationConstants;

namespace SkillSwap.Web.Controllers
{
    [Authorize(Policy = UserPolicyName)]
    public class BookingController : Controller
    {
        private readonly IBookingService bookingService;
        private readonly ISkillService skillService;
        private readonly IReviewService reviewService;

        public BookingController(
            IBookingService bookingService,
            ISkillService skillService,
            IReviewService reviewService)
        {
            this.bookingService = bookingService;
            this.skillService = skillService;
            this.reviewService = reviewService;
        }

        [HttpGet]
        public async Task<IActionResult> Create(int skillId)
        {
            var skill = await skillService.GetByIdAsync(skillId);

            if (skill == null)
            {
                return NotFound();
            }

            if (skill.OwnerId == GetUserId())
            {
                return Forbid();
            }

            ViewBag.Skill = skill;

            var model = new BookingFormModel
            {
                SkillId = skillId,
                ScheduledAt = DateTime.UtcNow.AddDays(1)
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            BookingFormModel model)
        {
            var skill = await skillService
                .GetByIdAsync(model.SkillId);

            if (skill == null)
            {
                return NotFound();
            }

            if (skill.OwnerId == GetUserId())
            {
                return Forbid();
            }

            ViewBag.Skill = skill;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            model.ScheduledAt = DateTime.SpecifyKind(
                model.ScheduledAt, DateTimeKind.Utc);

            if (model.ScheduledAt > DateTime.UtcNow.AddYears(1))
            {
                ModelState.AddModelError(
                    nameof(model.ScheduledAt),
                    "Bookings must be scheduled within one year.");

                return View(model);
            }

            try
            {
                int id = await bookingService
                    .CreateAsync(model, GetUserId());

                TempData["SuccessMessage"] =
                    "Booking request submitted successfully.";

                return RedirectToAction(
                    nameof(Details), new { id });
            }
            catch (ValidationException ex)
            {
                ModelState.AddModelError(
                    string.Empty, ex.Message);

                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> MyBookings()
        {
            var model = await bookingService
                .GetMyBookingsAsync(GetUserId());

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Received()
        {
            var model = await bookingService
                .GetReceivedBookingsAsync(GetUserId());

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Details(int id)
        {
            string userId = GetUserId();

            var model = await bookingService
                .GetByIdAsync(id, userId);

            if (model == null)
            {
                return NotFound();
            }

            ViewBag.CanReview = await reviewService
                .CanReviewAsync(id, userId);

            ViewBag.HasReview = await reviewService
                .ExistsAsync(id);

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Confirm(int id)
        {
            return await ExecuteBookingActionAsync(
                id,
                bookingService.ConfirmAsync,
                "Booking confirmed successfully.");
        }

        [HttpPost]
        public async Task<IActionResult> Reject(int id)
        {
            return await ExecuteBookingActionAsync(
                id,
                bookingService.RejectAsync,
                "Booking rejected. Credits have been refunded.");
        }

        [HttpPost]
        public async Task<IActionResult> Cancel(int id)
        {
            return await ExecuteBookingActionAsync(
                id,
                bookingService.CancelAsync,
                "Booking cancelled. Credits have been refunded.");
        }

        [HttpPost]
        public async Task<IActionResult> Complete(int id)
        {
            return await ExecuteBookingActionAsync(
                id,
                bookingService.CompleteAsync,
                "Booking completed successfully.");
        }

        private async Task<IActionResult> ExecuteBookingActionAsync(
            int id,
            Func<int, string, Task<bool>> action,
            string successMessage)
        {
            string userId = GetUserId();

            var booking = await bookingService
                .GetByIdAsync(id, userId);

            if (booking == null)
            {
                return NotFound();
            }

            bool result = await action(id, userId);

            if (result)
            {
                TempData["SuccessMessage"] = successMessage;
            }
            else
            {
                TempData["ErrorMessage"] =
                    "This action is not available for the current booking.";
            }

            return RedirectToAction(
                nameof(Details), new { id });
        }

        private string GetUserId()
        {
            return User.FindFirstValue(
                ClaimTypes.NameIdentifier)!;
        }
    }
}
