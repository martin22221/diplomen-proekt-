using System.Data;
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
        await dbContext.Database.MigrateAsync();
        await SeedCatalogAndRolesAsync(services);
    }


    public static async Task SeedCatalogAndRolesAsync(IServiceProvider services)
    {
        var dbContext = services.GetRequiredService<ApplicationDbContext>();
        var roleManager = services.GetRequiredService<RoleManager<IdentityRole>>();
        await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);
        await SeedRolesAsync(roleManager);
        await SeedCatalogAsync(dbContext);
        await transaction.CommitAsync();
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
        foreach (string name in new[] { "PLA", "PETG" })
        {
            if (!await dbContext.Materials.AnyAsync(material => material.Name == name))
            {
                dbContext.Materials.Add(new Material
                {
                    Name = name,
                    Description = "Примерен материал за демонстрация."
                });
            }
        }

        const string serviceName = "FDM принтиране";
        if (!await dbContext.PrintServices.AnyAsync(service => service.Name == serviceName))
        {
            dbContext.PrintServices.Add(new PrintService
            {
                Name = serviceName,
                Description = "Изработка по предоставен 3D модел след преглед и оферта."
            });
        }

        await dbContext.SaveChangesAsync();
    }
}
