using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.DependencyInjection;
using PrintingPlatform.Web.Models;

namespace PrintingPlatform.Web.Data.Seed;

public static class DemoUserInitializer
{
    public static async Task SeedAsync(
        IServiceProvider services, IReadOnlyCollection<(string Email, string Role, string Password)> accounts)
    {
        var users = services.GetRequiredService<UserManager<ApplicationUser>>();
        var db = services.GetRequiredService<ApplicationDbContext>();
        await using var transaction = await db.Database.BeginTransactionAsync();

        foreach (var account in accounts)
        {
            var existing = await users.FindByEmailAsync(account.Email);
            if (existing is not null)
            {
                var roles = await users.GetRolesAsync(existing);
                if (roles.Count != 1 || !roles.Contains(account.Role))
                {
                    throw new InvalidOperationException($"Демо адресът {account.Email} вече се използва от друг профил.");
                }

                continue;
            }

            var user = new ApplicationUser
            {
                Email = account.Email,
                UserName = account.Email,
                EmailConfirmed = true
            };
            EnsureSuccess(await users.CreateAsync(user, account.Password), account.Email);
            EnsureSuccess(await users.AddToRoleAsync(user, account.Role), account.Email);
        }

        await transaction.CommitAsync();
    }

    private static void EnsureSuccess(IdentityResult result, string email)
    {
        if (!result.Succeeded)
        {
            var codes = string.Join(", ", result.Errors.Select(error => error.Code));
            throw new InvalidOperationException($"Демо профилът {email} не може да се създаде ({codes}).");
        }
    }
}
