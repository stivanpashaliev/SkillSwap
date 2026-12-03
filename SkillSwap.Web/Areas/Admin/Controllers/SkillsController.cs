
using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SkillSwap.Services.Interfaces;

using static SkillSwap.Common.ApplicationConstants;

namespace SkillSwap.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = AdministratorPolicyName)]
    [AutoValidateAntiforgeryToken]
    public class SkillsController : Controller
    {
        private readonly IAdminModerationService moderationService;

        public SkillsController(
            IAdminModerationService moderationService)
        {
            this.moderationService = moderationService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await moderationService
                .GetSkillsAsync();

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Deactivate(int id)
        {
            return await ChangeStatusAsync(id, false);
        }

        [HttpPost]
        public async Task<IActionResult> Activate(int id)
        {
            return await ChangeStatusAsync(id, true);
        }

        private async Task<IActionResult> ChangeStatusAsync(
            int id, bool isActive)
        {
            try
            {
                bool success = await moderationService
                    .SetSkillStatusAsync(id, isActive);

                if (!success)
                {
                    return NotFound();
                }

                TempData["SuccessMessage"] = isActive
                    ? "Skill activated successfully."
                    : "Skill deactivated successfully.";
            }
            catch (ValidationException ex)
            {
                TempData["ErrorMessage"] = ex.Message;
            }

            return RedirectToAction(nameof(Index));
        }
    }
}
