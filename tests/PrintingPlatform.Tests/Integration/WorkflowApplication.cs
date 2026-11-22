using System.Net;
using System.Text.RegularExpressions;
using Microsoft.AspNetCore.DataProtection;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Data.SqlClient;
using Microsoft.Data.Sqlite;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Logging;
using PrintingPlatform.Web.Common;
using PrintingPlatform.Web.Data;
using PrintingPlatform.Web.Data.Seed;
using PrintingPlatform.Web.Models;
using PrintingPlatform.Web.Services;
using Xunit;

namespace PrintingPlatform.Tests.Integration;

public sealed class WorkflowApplication : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly string _storage = Path.Combine(Path.GetTempPath(), $"printingplatform-test-{Guid.NewGuid():N}");
    private readonly string _sqlite = $"Data Source=printingplatform-{Guid.NewGuid():N};Mode=Memory;Cache=Shared";
    private readonly string? _sqlServer = GetTestSqlServer();
    private readonly string _password = NewPassword();
    private readonly OrderWriteGate _orderWriteGate = new();
    private SqliteConnection? _anchor;

    public bool UsesSqlServer => _sqlServer is not null;

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Development");
        builder.UseSetting("ConnectionStrings:DefaultConnection", "Server=localhost;Database=TestPlaceholder;Integrated Security=True");
        builder.ConfigureLogging(logging => logging.ClearProviders());
        builder.ConfigureServices(services =>
        {
            services.AddDataProtection().UseEphemeralDataProtectionProvider();
            services.RemoveAll<ApplicationDbContext>();
            services.AddScoped<ApplicationDbContext>(provider =>
            {
                var options = new DbContextOptionsBuilder<ApplicationDbContext>().UseApplicationServiceProvider(provider);
                return _sqlServer is null
                    ? new SqliteTestContext(options.UseSqlite(_sqlite).Options)
                    : new ApplicationDbContext(options.UseSqlServer(_sqlServer).AddInterceptors(_orderWriteGate).Options);
            });
            services.RemoveAll<ModelFileStorage>();
            services.AddSingleton(new ModelFileStorage(_storage));
        });
    }

    public async Task InitializeAsync()
    {
        if (_sqlServer is null)
        {
            _anchor = new SqliteConnection(_sqlite);
            await _anchor.OpenAsync();
        }

        using var scope = Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<ApplicationDbContext>();
        if (_sqlServer is null)
        {
            await db.Database.EnsureCreatedAsync();
            await DbInitializer.SeedCatalogAndRolesAsync(scope.ServiceProvider);
        }
        else
        {
            await DbInitializer.SeedAsync(scope.ServiceProvider);
        }

        await DemoUserInitializer.SeedAsync(scope.ServiceProvider,
            new[] { RoleNames.Customer, RoleNames.Operator, RoleNames.Administrator }
                .Select(role => (DemoAccounts.Email(role), role, _password)).ToArray());
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        if (_anchor is not null)
        {
            await _anchor.DisposeAsync();
        }

        if (Directory.Exists(_storage))
        {
            foreach (string file in Directory.EnumerateFiles(_storage))
            {
                File.Delete(file);
            }

            Directory.Delete(_storage);
        }
    }

    public HttpClient NewClient() => CreateClient(new WebApplicationFactoryClientOptions
    {
        BaseAddress = new Uri("https://localhost"),
        AllowAutoRedirect = false
    });

    public async Task<HttpClient> LoginAsync(string role)
    {
        var client = NewClient();
        using var response = await AttemptDemoLoginAsync(client, role);
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return client;
    }

    public async Task<HttpResponseMessage> AttemptDemoLoginAsync(HttpClient client, string role)
    {
        const string page = "/Identity/Account/Login";
        var token = await GetTokenAsync(client, page);
        return await PostAsync(client, page, token,
            ("Input.Email", DemoAccounts.Email(role)), ("Input.Password", _password));
    }

    public async Task<(HttpClient Client, string Email)> RegisterAsync()
    {
        var client = NewClient();
        const string page = "/Identity/Account/Register";
        string email = $"test-{Guid.NewGuid():N}@example.test";
        string password = NewPassword();
        var token = await GetTokenAsync(client, page);
        using var response = await PostAsync(client, page, token, ("Input.Email", email),
            ("Input.Password", password), ("Input.ConfirmPassword", password), ("Input.Role", RoleNames.Administrator));
        Assert.Equal(HttpStatusCode.Redirect, response.StatusCode);
        return (client, email);
    }

    public static async Task<string> GetTokenAsync(HttpClient client, string route)
    {
        using var response = await client.GetAsync(route);
        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        string html = await response.Content.ReadAsStringAsync();
        var tag = Regex.Match(html, """<input\b[^>]*\bname="__RequestVerificationToken"[^>]*>""");
        Assert.True(tag.Success, $"Missing form token for {route}.");
        var token = Regex.Match(tag.Value, """\bvalue="([^"]+)"(?=\s|>)""");
        Assert.True(token.Success, $"Missing form token value for {route}.");
        return WebUtility.HtmlDecode(token.Groups[1].Value);
    }

    public static async Task<HttpResponseMessage> PostAsync(
        HttpClient client, string route, string token, params (string Name, string Value)[] fields)
    {
        using var content = new FormUrlEncodedContent(fields.Append(("__RequestVerificationToken", token))
            .Select(field => new KeyValuePair<string, string>(field.Item1, field.Item2)));
        return await client.PostAsync(route, content);
    }

    public async Task<TResult> QueryAsync<TResult>(Func<ApplicationDbContext, Task<TResult>> query)
    {
        using var scope = Services.CreateScope();
        return await query(scope.ServiceProvider.GetRequiredService<ApplicationDbContext>());
    }

    public static string NewPassword() => "Aa7!" + Guid.NewGuid().ToString("N");

    public void SynchronizeNextTwoOrderWrites() => _orderWriteGate.Arm();

    private static string? GetTestSqlServer()
    {
        var server = Environment.GetEnvironmentVariable("PRINTINGPLATFORM_TEST_SQL_SERVER");
        return string.IsNullOrWhiteSpace(server)
            ? null
            : new SqlConnectionStringBuilder(server)
            {
                InitialCatalog = $"PrintingPlatform_Stage2_Test_{Guid.NewGuid():N}",
                AttachDBFilename = string.Empty
            }.ConnectionString;
    }

    private sealed class SqliteTestContext(DbContextOptions<ApplicationDbContext> options) : ApplicationDbContext(options)
    {
        protected override void OnModelCreating(ModelBuilder builder)
        {
            base.OnModelCreating(builder);
            foreach (var entityType in builder.Model.GetEntityTypes())
            {
                foreach (var property in entityType.GetProperties())
                {
                    if (property.ClrType == typeof(DateTimeOffset) || property.ClrType == typeof(DateTimeOffset?))
                    {
                        property.SetValueConverter(new DateTimeOffsetToBinaryConverter());
                    }
                }
            }

            builder.Entity<PrintRequest>().Property(item => item.RowVersion).HasDefaultValueSql("randomblob(8)");
            builder.Entity<Quote>().Property(item => item.RowVersion).HasDefaultValueSql("randomblob(8)");
            builder.Entity<Order>().Property(item => item.RowVersion).HasDefaultValueSql("randomblob(8)");
        }
    }

    private sealed class OrderWriteGate : SaveChangesInterceptor
    {
        private TaskCompletionSource? _pair;
        private int _arrivals;

        public void Arm()
        {
            _arrivals = 0;
            _pair = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        }

        public override async ValueTask<InterceptionResult<int>> SavingChangesAsync(
            DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            var pair = _pair;
            if (pair is null || eventData.Context?.ChangeTracker.Entries<Order>()
                    .Any(entry => entry.State == EntityState.Added) != true)
            {
                return result;
            }

            if (Interlocked.Increment(ref _arrivals) == 2)
            {
                _pair = null;
                pair.SetResult();
            }

            await pair.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            return result;
        }
    }
}
