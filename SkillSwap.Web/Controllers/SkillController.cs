
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;
using System.ComponentModel.DataAnnotations;

using SkillSwap.Services.Interfaces;
using SkillSwap.Web.ViewModels.Skill;

using static SkillSwap.Common.ApplicationConstants;

namespace SkillSwap.Web.Controllers
{
    [Authorize(Policy = UserPolicyName)]
    public class SkillController : Controller
    {
        private readonly ISkillService skillService;
        private readonly IReviewService reviewService;
        private readonly IFavoriteService favoriteService;

        public SkillController(
            ISkillService skillService,
            IReviewService reviewService,
            IFavoriteService favoriteService)
        {
            this.skillService = skillService;
            this.reviewService = reviewService;
            this.favoriteService = favoriteService;
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Index(
            SkillQueryModel model)
        {
            if (!ModelState.IsValid)
            {
                return BadRequest();
            }

            model = await skillService.GetAllAsync(model);

            return View(model);
        }

        [HttpGet]
        [AllowAnonymous]
        public async Task<IActionResult> Details(int id)
        {
            var model = await skillService.GetByIdAsync(id);

            if (model == null)
            {
                return NotFound();
            }

            ViewBag.ReviewSummary = await reviewService
                .GetSkillSummaryAsync(id);

            ViewBag.Reviews = await reviewService
                .GetBySkillIdAsync(id);

            string? userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            ViewBag.IsFavorite =
                !string.IsNullOrEmpty(userId) &&
                await favoriteService.IsFavoriteAsync(id, userId);

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> MySkills()
        {
            var model = await skillService
                .GetMySkillsAsync(GetUserId());

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Create()
        {
            var model = new SkillFormModel
            {
                Categories = await skillService
                    .GetCategoriesAsync()
            };

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            SkillFormModel model)
        {
            if (ModelState.IsValid)
            {
                try
                {
                    int id = await skillService
                        .CreateAsync(model, GetUserId());

                    TempData["SuccessMessage"] =
                        "Skill created successfully.";

                    return RedirectToAction(
                        nameof(Details), new { id });
                }
                catch (ValidationException ex)
                {
                    ModelState.AddModelError(
                        string.Empty, ex.Message);
                }
            }

            model.Categories = await skillService
                .GetCategoriesAsync();

            return View(model);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            if (!await skillService.ExistsAsync(id))
            {
                return NotFound();
            }

            if (!await skillService.IsOwnerAsync(
                id, GetUserId()))
            {
                return Forbid();
            }

            var model = await skillService
                .GetForEditAsync(id, GetUserId());

            if (model == null)
            {
                return NotFound();
            }

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(
            int id, SkillFormModel model)
        {
            if (!await skillService.ExistsAsync(id))
            {
                return NotFound();
            }

            if (!await skillService.IsOwnerAsync(
                id, GetUserId()))
            {
                return Forbid();
            }

            if (ModelState.IsValid)
            {
                try
                {
                    bool result = await skillService
                        .EditAsync(id, model, GetUserId());

                    if (!result)
                    {
                        return NotFound();
                    }

                    TempData["SuccessMessage"] =
                        "Skill updated successfully.";

                    return RedirectToAction(
                        nameof(Details), new { id });
                }
                catch (ValidationException ex)
                {
                    ModelState.AddModelError(
                        string.Empty, ex.Message);
                }
            }

            model.Categories = await skillService
                .GetCategoriesAsync();

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Deactivate(int id)
        {
            if (!await skillService.ExistsAsync(id))
            {
                return NotFound();
            }

            if (!await skillService.IsOwnerAsync(
                id, GetUserId()))
            {
                return Forbid();
            }

            bool result = await skillService
                .DeactivateAsync(id, GetUserId());

            if (!result)
            {
                return NotFound();
            }

            TempData["SuccessMessage"] =
                "Skill deactivated successfully.";

            return RedirectToAction(nameof(MySkills));
        }

        private string GetUserId()
        {
            return User.FindFirstValue(
                ClaimTypes.NameIdentifier)!;
        }
    }
}
