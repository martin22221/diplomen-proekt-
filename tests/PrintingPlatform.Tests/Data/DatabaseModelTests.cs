using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.Extensions;
using Xunit;

namespace PrintingPlatform.Tests.Data;

public class DatabaseModelTests
{
    [Fact]
    public void RefactoredModel_MatchesExistingMigration()
    {
        // Използваме същите Identity настройки като приложението, без SQL връзка.
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:DefaultConnection"] =
                    "Server=localhost;Database=ModelCheck;Integrated Security=True;TrustServerCertificate=True"
            })
            .Build();

        var services = new ServiceCollection();
        services.AddLogging();
        services.AddApplicationServices(configuration);

        using var provider = services.BuildServiceProvider();
        using var scope = provider.CreateScope();
        var dbContext = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();

        Assert.False(dbContext.Database.HasPendingModelChanges());
    }
}
