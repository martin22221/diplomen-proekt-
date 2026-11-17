using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using PrintingPlatform.Web.Common;
using PrintingPlatform.Web.Models;
using Microsoft.Extensions.DependencyInjection;

namespace PrintingPlatform.Web.Data.Seed;

public static class DbInitializer
{
    public static async Task SeedAsync(IServiceProvider services)
    {
        var dbContext = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();

        await dbContext.Database.MigrateAsync();
        await SeedRolesAsync(roleManager);
        await SeedCatalogAsync(dbContext);
    }

    private static async Task SeedRolesAsync(RoleManager<IdentityRole> roleManager)
    {
        string[] roleNames =
        {
            RoleNames.Customer,
            RoleNames.Operator,
            RoleNames.Administrator
        };

        foreach (string roleName in roleNames)
        {
            if (await roleManager.RoleExistsAsync(roleName))
            {
                continue;
            }

            IdentityResult result = await roleManager.CreateAsync(new IdentityRole(roleName));

            if (!result.Succeeded)
            {
                string errors = string.Join("; ", result.Errors.Select(error => error.Description));
                throw new InvalidOperationException(errors);
            }
        }
    }

    private static async Task SeedCatalogAsync(ApplicationDbContext dbContext)
    {
        if (!await dbContext.Materials.AnyAsync())
        {
            dbContext.Materials.AddRange(
                new Material
                {
                    Name = "PLA",
                    Description = "Примерен материал за демонстрация."
                },
                new Material
                {
                    Name = "PETG",
                    Description = "Примерен материал за демонстрация."
                });
        }

        if (!await dbContext.PrintServices.AnyAsync())
        {
            dbContext.PrintServices.Add(new PrintService
            {
                Name = "FDM принтиране",
                Description = "Изработка по предоставен 3D модел след преглед и оферта."
            });
        }

        await dbContext.SaveChangesAsync();
    }
}
