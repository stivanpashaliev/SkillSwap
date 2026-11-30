
using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using SkillSwap.Data.Models;

using static SkillSwap.Common.EntityValidationConstants.ApplicationUser;
using static SkillSwap.Common.ApplicationConstants;

namespace SkillSwap.Web.Areas.Identity.Pages.Account.Manage
{
    [Authorize(Policy = UserPolicyName)]
    public class IndexModel : PageModel
    {
        private readonly UserManager<ApplicationUser> userManager;

        public IndexModel(UserManager<ApplicationUser> userManager)
        {
            this.userManager = userManager;
        }

        public string Email { get; set; } = string.Empty;

        public int CreditBalance { get; set; }

        public DateTime MemberSince { get; set; }

        [TempData]
        public string? StatusMessage { get; set; }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public class InputModel
        {
            [Required]
            [StringLength(FullNameMaxLength, MinimumLength = 2)]
            [Display(Name = "Full Name")]
            public string FullName { get; set; } = string.Empty;

            [StringLength(BioMaxLength)]
            [Display(Name = "About Me")]
            public string? Bio { get; set; }
        }

        private void LoadUserDetails(ApplicationUser user)
        {
            Email = user.Email ?? string.Empty;
            CreditBalance = user.CreditBalance;
            MemberSince = user.CreatedAt;
        }

        public async Task<IActionResult> OnGetAsync()
        {
            var user = await userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound();
            }

            LoadUserDetails(user);

            Input = new InputModel
            {
                FullName = user.FullName,
                Bio = user.Bio
            };

            return Page();
        }

        public async Task<IActionResult> OnPostAsync()
        {
            var user = await userManager.GetUserAsync(User);

            if (user == null)
            {
                return NotFound();
            }

            LoadUserDetails(user);

            if (!ModelState.IsValid)
            {
                return Page();
            }

            user.FullName = Input.FullName.Trim();
            user.Bio = Input.Bio?.Trim();

            var result = await userManager.UpdateAsync(user);

            if (!result.Succeeded)
            {
                foreach (var error in result.Errors)
                {
                    ModelState.AddModelError(
                        string.Empty, error.Description);
                }

                return Page();
            }

            StatusMessage = "Your profile has been updated.";

            return RedirectToPage();
        }
    }
}
