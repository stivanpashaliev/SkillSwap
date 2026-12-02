
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using System.Security.Claims;

using SkillSwap.Services.Interfaces;

using static SkillSwap.Common.ApplicationConstants;

namespace SkillSwap.Web.Controllers
{
    [Authorize(Policy = UserPolicyName)]
    public class CreditController : Controller
    {
        private readonly ICreditService creditService;

        public CreditController(ICreditService creditService)
        {
            this.creditService = creditService;
        }

        [HttpGet]
        public async Task<IActionResult> Wallet()
        {
            string? userId = User.FindFirstValue(
                ClaimTypes.NameIdentifier);

            if (string.IsNullOrEmpty(userId))
            {
                return Challenge();
            }

            var model = await creditService
                .GetWalletAsync(userId);

            return View(model);
        }
    }
}
