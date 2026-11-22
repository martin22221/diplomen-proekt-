using Microsoft.AspNetCore.Identity;
using PrintingPlatform.Web.Common;
using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.Data;

public sealed class CustomerRegistration(
    ApplicationDbContext db, UserManager<ApplicationUser> users, RoleManager<IdentityRole> roles)
{
    public async Task<IdentityResult> CreateAsync(ApplicationUser user, string password)
    {
        if (!await roles.RoleExistsAsync(RoleNames.Customer))
        {
            return IdentityResult.Failed(new IdentityError
            {
                Description = "Регистрацията временно не е достъпна. Ролята на клиент не е настроена."
            });
        }

        await using var transaction = await db.Database.BeginTransactionAsync();
        var result = await users.CreateAsync(user, password);
        if (!result.Succeeded)
        {
            return result;
        }

        result = await users.AddToRoleAsync(user, RoleNames.Customer);
        if (result.Succeeded)
        {
            await transaction.CommitAsync();
        }

        return result;
    }
}
