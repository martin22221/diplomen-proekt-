using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using PrintingPlatform.Web.Common;
using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.Extensions;

public sealed class DemoAwareSignInManager(
    UserManager<ApplicationUser> users,
    IHttpContextAccessor accessor,
    IUserClaimsPrincipalFactory<ApplicationUser> claims,
    IOptions<IdentityOptions> options,
    ILogger<SignInManager<ApplicationUser>> logger,
    IAuthenticationSchemeProvider schemes,
    IUserConfirmation<ApplicationUser> confirmation,
    IWebHostEnvironment environment)
    : SignInManager<ApplicationUser>(users, accessor, claims, options, logger, schemes, confirmation)
{
    public override Task<bool> CanSignInAsync(ApplicationUser user) =>
        (DemoAccounts.IsDemoEmail(user.Email) || DemoAccounts.IsDemoEmail(user.UserName)) && !environment.IsDevelopment()
            ? Task.FromResult(false)
            : base.CanSignInAsync(user);
}
