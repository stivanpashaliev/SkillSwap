
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

using SkillSwap.Services.Interfaces;

using static SkillSwap.Common.ApplicationConstants;

namespace SkillSwap.Web.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Policy = AdministratorPolicyName)]
    public class DashboardController : Controller
    {
        private readonly IAdminService adminService;

        public DashboardController(
            IAdminService adminService)
        {
            this.adminService = adminService;
        }

        [HttpGet]
        public async Task<IActionResult> Index()
        {
            var model = await adminService
                .GetDashboardAsync();

            return View(model);
        }
    }
}
