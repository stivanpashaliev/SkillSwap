
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

using SkillSwap.Services.Interfaces;

using static SkillSwap.Common.ApplicationConstants;

namespace SkillSwap.Web.Controllers
{
    [Authorize(Policy = UserPolicyName)]
    public class FavoriteController : Controller
    {
        private readonly IFavoriteService favoriteService;

        public FavoriteController(
            IFavoriteService favoriteService)
        {
            this.favoriteService = favoriteService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await favoriteService
                .GetMyFavoritesAsync(GetUserId());

            return View(model);
        }

        [HttpPost]
        public async Task<IActionResult> Add(int skillId)
        {
            bool result = await favoriteService
                .AddAsync(skillId, GetUserId());

            if (result)
            {
                TempData["SuccessMessage"] =
                    "Skill added to your favorites.";
            }
            else
            {
                TempData["ErrorMessage"] =
                    "This skill cannot be added to your favorites.";
            }

            return RedirectToAction(
                "Details", "Skill",
                new { id = skillId });
        }

        [HttpPost]
        public async Task<IActionResult> Remove(
            int skillId, string? returnUrl = null)
        {
            bool result = await favoriteService
                .RemoveAsync(skillId, GetUserId());

            if (result)
            {
                TempData["SuccessMessage"] =
                    "Skill removed from your favorites.";
            }
            else
            {
                TempData["ErrorMessage"] =
                    "This skill was not found in your favorites.";
            }

            if (!string.IsNullOrWhiteSpace(returnUrl) &&
                Url.IsLocalUrl(returnUrl))
            {
                return LocalRedirect(returnUrl);
            }

            return RedirectToAction(nameof(Index));
        }

        private string GetUserId()
        {
            return User.FindFirstValue(
                ClaimTypes.NameIdentifier)!;
        }
    }
}
