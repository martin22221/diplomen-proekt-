using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using PrintingPlatform.Web.Common;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.Models;
using PrintingPlatform.Web.Services;
using PrintingPlatform.Web.Services.Interfaces;

namespace PrintingPlatform.Web.Extensions;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddApplicationServices(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        string? connectionString = configuration.GetConnectionString("DefaultConnection");

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                "Настройте ConnectionStrings:DefaultConnection чрез Manage User Secrets. Вижте README.md.");
        }

        services.AddDbContext<ApplicationDbContext>(options =>
            options.UseSqlServer(connectionString));

        services.AddDefaultIdentity<ApplicationUser>(options =>
        {
            options.User.RequireUniqueEmail = true;
            options.Password.RequiredLength = 10;
        })
        .AddRoles<IdentityRole>()
        .AddSignInManager<DemoAwareSignInManager>()
        .AddEntityFrameworkStores<ApplicationDbContext>();

        services.ConfigureApplicationCookie(options =>
        {
            options.Cookie.Name = "PrintingPlatform.Auth";
            options.Cookie.HttpOnly = true;
            options.Cookie.SameSite = SameSiteMode.Lax;
            options.Cookie.SecurePolicy = CookieSecurePolicy.Always;
            options.LoginPath = "/Identity/Account/Login";
            options.AccessDeniedPath = "/Home/AccessDenied";
            var validatePrincipal = options.Events.OnValidatePrincipal;
            options.Events.OnValidatePrincipal = async context =>
            {
                var environment = context.HttpContext.RequestServices.GetRequiredService<IWebHostEnvironment>();
                if (!environment.IsDevelopment() && DemoAccounts.IsDemoEmail(context.Principal?.Identity?.Name))
                {
                    context.RejectPrincipal();
                    return;
                }

                await validatePrincipal(context);
            };
        });

        services.AddControllersWithViews(options =>
        {
            options.Filters.Add(new AutoValidateAntiforgeryTokenAttribute());
        });
        services.AddRazorPages();
        services.AddAuthorization(options =>
        {
            options.AddPolicy(AccessPolicies.Customer, policy => policy.RequireAuthenticatedUser()
                .RequireAssertion(context => AccessPolicies.IsCustomer(context.User)));
            options.AddPolicy(AccessPolicies.ModelFile, policy => policy.RequireAuthenticatedUser()
                .RequireAssertion(context => AccessPolicies.IsCustomer(context.User) ||
                    context.User.IsInRole(RoleNames.Operator)));
        });
        services.AddScoped<PrintingRepository>();
        services.AddScoped<CustomerRegistration>();
        services.AddScoped<IOrderWorkflow, OrderWorkflow>();
        services.AddScoped<PrintingWorkflow>();
        services.AddScoped<CatalogEditor>();
        services.AddSingleton(TimeProvider.System);
        services.AddSingleton(provider =>
        {
            var environment = provider.GetRequiredService<IWebHostEnvironment>();
            var root = Path.GetFullPath(configuration["ModelStorage:Path"] ?? "uploads", environment.ContentRootPath);
            string relative = Path.GetRelativePath(
                environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot"), root);
            if (!Path.IsPathRooted(relative) &&
                relative != ".." && !relative.StartsWith(".." + Path.DirectorySeparatorChar, StringComparison.Ordinal))
            {
                throw new InvalidOperationException("ModelStorage:Path трябва да е извън wwwroot.");
            }

            return new ModelFileStorage(root);
        });

        return services;
    }
}
