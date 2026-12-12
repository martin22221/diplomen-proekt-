using Microsoft.AspNetCore.StaticFiles;
using PrintingPlatform.Web.Common;
using PrintingPlatform.Web.Data.Seed;
using PrintingPlatform.Web.Extensions;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddApplicationServices(builder.Configuration);

var app = builder.Build();

if (!app.Environment.IsDevelopment())
{
    app.UseExceptionHandler("/Home/Error");
    app.UseHsts();
}

app.UseStatusCodePagesWithReExecute("/Home/Status", "?code={0}");
app.UseHttpsRedirection();
var contentTypes = new FileExtensionContentTypeProvider();
contentTypes.Mappings[".stl"] = "model/stl";
app.UseStaticFiles(new StaticFileOptions { ContentTypeProvider = contentTypes });
app.UseRouting();
app.UseAuthentication();
app.UseAuthorization();

app.MapControllerRoute(
    name: "areas",
    pattern: "{area:exists}/{controller=Dashboard}/{action=Index}/{id?}");

app.MapControllerRoute(
    name: "default",
    pattern: "{controller=Home}/{action=Index}/{id?}");

app.MapRazorPages();


bool seedDemo = args.Contains("--seed-demo");
if (args.Contains("--seed") || seedDemo)
{
    if (seedDemo && !app.Environment.IsDevelopment())
    {
        throw new InvalidOperationException("--seed-demo е достъпно само в Development.");
    }


    var demoAccounts = seedDemo
        ? new[] { RoleNames.Customer, RoleNames.Operator, RoleNames.Administrator }
            .Select(role =>
            {
                string key = $"DemoUsers:{role}Password";
                string? password = app.Configuration[key];
                if (string.IsNullOrWhiteSpace(password))
                {
                    throw new InvalidOperationException($"Липсва настройката {key}.");
                }

                return (Email: DemoAccounts.Email(role), Role: role, Password: password);
            })
            .ToArray()
        : [];

    using var scope = app.Services.CreateScope();
    await DbInitializer.SeedAsync(scope.ServiceProvider);
    if (seedDemo)
    {
        await DemoUserInitializer.SeedAsync(scope.ServiceProvider, demoAccounts);
    }

    return;
}

app.Run();

public partial class Program
{
}
