
using System.ComponentModel.DataAnnotations;

using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;

using SkillSwap.Data.Models;
using SkillSwap.Data.Models.Enums;

using static SkillSwap.Common.ApplicationConstants;
using static SkillSwap.Common.EntityValidationConstants.ApplicationUser;

namespace SkillSwap.Web.Areas.Identity.Pages.Account
{
    [AllowAnonymous]
    public class RegisterModel : PageModel
    {
        private readonly UserManager<ApplicationUser> userManager;
        private readonly SignInManager<ApplicationUser> signInManager;

        public RegisterModel(
            UserManager<ApplicationUser> userManager,
            SignInManager<ApplicationUser> signInManager)
        {
            this.userManager = userManager;
            this.signInManager = signInManager;
        }

        [BindProperty]
        public InputModel Input { get; set; } = new();

        public string? ReturnUrl { get; set; }

        public class InputModel
        {
            [Required]
            [StringLength(FullNameMaxLength, MinimumLength = 2)]
            [Display(Name = "Full Name")]
            public string FullName { get; set; } = string.Empty;

            [Required]
            [EmailAddress]
            public string Email { get; set; } = string.Empty;

            [Required]
            [StringLength(100, MinimumLength = 8)]
            [DataType(DataType.Password)]
            public string Password { get; set; } = string.Empty;

            [Required]
            [DataType(DataType.Password)]
            [Display(Name = "Confirm Password")]
            [Compare(nameof(Password))]
            public string ConfirmPassword { get; set; } = string.Empty;
        }

        public void OnGet(string? returnUrl = null)
        {
            ReturnUrl = returnUrl;
        }

        public async Task<IActionResult> OnPostAsync(
            string? returnUrl = null)
        {
            ReturnUrl = returnUrl ?? Url.Content("~/");

            if (!ModelState.IsValid)
            {
                return Page();
            }

            var user = new ApplicationUser
            {
                FullName = Input.FullName.Trim(),
                UserName = Input.Email.Trim(),
                Email = Input.Email.Trim(),
                CreditBalance = InitialCreditBalance,
                CreatedAt = DateTime.UtcNow
            };

            user.Transactions.Add(new CreditTransaction
            {
                UserId = user.Id,
                User = user,
                Amount = InitialCreditBalance,
                Type = TransactionType.InitialBonus,
                CreatedAt = DateTime.UtcNow
            });

            var result = await userManager.CreateAsync(
                user, Input.Password);

            if (result.Succeeded)
            {
                await signInManager.SignInAsync(
                    user, isPersistent: false);

                return LocalRedirect(
                    Url.IsLocalUrl(ReturnUrl)
                        ? ReturnUrl
                        : Url.Content("~/"));
            }

            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(
                    string.Empty, error.Description);
            }

            return Page();
        }
    }
}
