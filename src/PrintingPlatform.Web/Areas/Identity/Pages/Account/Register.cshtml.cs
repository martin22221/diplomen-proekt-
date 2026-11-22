using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.RazorPages;
using PrintingPlatform.Web.Common;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.Areas.Identity.Pages.Account;

[AllowAnonymous]
public sealed class RegisterModel(CustomerRegistration registration, SignInManager<ApplicationUser> signIn) : PageModel
{
    [BindProperty]
    public RegistrationInput Input { get; set; } = new();

    [BindProperty(SupportsGet = true)]
    public string? ReturnUrl { get; set; }

    public async Task<IActionResult> OnPostAsync()
    {
        if (!ModelState.IsValid)
        {
            return Page();
        }

        string email = Input.Email.Trim();
        if (DemoAccounts.IsDemoEmail(email))
        {
            ModelState.AddModelError("Input.Email", "Изберете друг имейл адрес.");
            return Page();
        }

        var user = new ApplicationUser { Email = email, UserName = email };
        var result = await registration.CreateAsync(user, Input.Password);
        if (!result.Succeeded)
        {
            foreach (var error in result.Errors)
            {
                ModelState.AddModelError(string.Empty, error.Description);
            }

            return Page();
        }

        await signIn.SignInAsync(user, isPersistent: false);
        return LocalRedirect(Url.IsLocalUrl(ReturnUrl) ? ReturnUrl! : "/");
    }

    public sealed class RegistrationInput
    {
        [Required, EmailAddress, StringLength(254)]
        [Display(Name = "Имейл")]
        public string Email { get; set; } = string.Empty;

        [Required, StringLength(128, MinimumLength = 10), DataType(DataType.Password)]
        [Display(Name = "Парола")]
        public string Password { get; set; } = string.Empty;

        [Required, DataType(DataType.Password), Compare(nameof(Password))]
        [Display(Name = "Потвърдете паролата")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }
}
