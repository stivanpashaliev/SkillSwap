
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.ComponentModel.DataAnnotations;
using System.Security.Claims;

using SkillSwap.Services.Interfaces;
using SkillSwap.Web.ViewModels.Review;

using static SkillSwap.Common.ApplicationConstants;

namespace SkillSwap.Web.Controllers
{
    [Authorize(Policy = UserPolicyName)]
    public class ReviewController : Controller
    {
        private readonly IReviewService reviewService;
        private readonly IBookingService bookingService;

        public ReviewController(
            IReviewService reviewService,
            IBookingService bookingService)
        {
            this.reviewService = reviewService;
            this.bookingService = bookingService;
        }

        [HttpGet]
        public async Task<IActionResult> Create(int bookingId)
        {
            string userId = GetUserId();

            var booking = await bookingService
                .GetByIdAsync(bookingId, userId);

            if (booking == null)
            {
                return NotFound();
            }

            if (!await reviewService.CanReviewAsync(
                bookingId, userId))
            {
                TempData["ErrorMessage"] =
                    "You cannot review this booking.";

                return RedirectToAction(
                    "Details", "Booking",
                    new { id = bookingId });
            }

            ViewBag.Booking = booking;

            var model = new ReviewFormModel
            {
                BookingId = bookingId,
                Rating = 5
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            ReviewFormModel model)
        {
            string userId = GetUserId();

            var booking = await bookingService
                .GetByIdAsync(model.BookingId, userId);

            if (booking == null)
            {
                return NotFound();
            }

            if (!await reviewService.CanReviewAsync(
                model.BookingId, userId))
            {
                TempData["ErrorMessage"] =
                    "You cannot review this booking.";

                return RedirectToAction(
                    "Details", "Booking",
                    new { id = model.BookingId });
            }

            ViewBag.Booking = booking;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                await reviewService.CreateAsync(
                    model, userId);

                TempData["SuccessMessage"] =
                    "Your review has been submitted successfully.";

                return RedirectToAction(
                    "Details", "Booking",
                    new { id = model.BookingId });
            }
            catch (ValidationException ex)
            {
                ModelState.AddModelError(
                    string.Empty, ex.Message);

                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> MyReviews()
        {
            var model = await reviewService
                .GetMyReviewsAsync(GetUserId());

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Received()
        {
            var model = await reviewService
                .GetByOwnerIdAsync(GetUserId());

            ViewBag.Summary = await reviewService
                .GetOwnerSummaryAsync(GetUserId());

            return View(model);
        }

        private string GetUserId()
        {
            return User.FindFirstValue(
                ClaimTypes.NameIdentifier)!;
        }
    }
}
