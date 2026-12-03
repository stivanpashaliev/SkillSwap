
using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SkillSwap.Services.Interfaces;
using SkillSwap.Web.ViewModels.Admin;

using static SkillSwap.Common.ApplicationConstants;

namespace SkillSwap.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = AdministratorPolicyName)]
    [AutoValidateAntiforgeryToken]
    public class CategoriesController : Controller
    {
        private readonly IAdminModerationService moderationService;

        public CategoriesController(
            IAdminModerationService moderationService)
        {
            this.moderationService = moderationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await moderationService
                .GetCategoriesAsync();

            return View(model);
        }

        [HttpGet]
        public IActionResult Create()
        {
            return View(new CategoryFormModel());
        }

        [HttpPost]
        public async Task<IActionResult> Create(
            CategoryFormModel model)
        {
            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                await moderationService
                    .CreateCategoryAsync(model);

                TempData["SuccessMessage"] =
                    "Category created successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (ValidationException ex)
            {
                ModelState.AddModelError(
                    string.Empty, ex.Message);

                return View(model);
            }
        }

        [HttpGet]
        public async Task<IActionResult> Edit(int id)
        {
            var model = await moderationService
                .GetCategoryForEditAsync(id);

            if (model == null)
            {
                return NotFound();
            }

            ViewData["CategoryId"] = id;

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Edit(
            int id, CategoryFormModel model)
        {
            ViewData["CategoryId"] = id;

            if (!ModelState.IsValid)
            {
                return View(model);
            }

            try
            {
                bool success = await moderationService
                    .EditCategoryAsync(id, model);

                if (!success)
                {
                    return NotFound();
                }

                TempData["SuccessMessage"] =
                    "Category updated successfully.";

                return RedirectToAction(nameof(Index));
            }
            catch (ValidationException ex)
            {
                ModelState.AddModelError(
                    string.Empty, ex.Message);

                return View(model);
            }
        }
    }
}
