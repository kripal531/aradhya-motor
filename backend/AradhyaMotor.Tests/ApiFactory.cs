using System.Net.Http.Json;
using AradhyaMotor.Api.Data;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace AradhyaMotor.Tests;

/// <summary>
/// Runs the real API against a throw-away PostgreSQL database (LionMoter_Test by default).
/// Override with the environment variable AM_TEST_CONNECTION.
/// </summary>
public class ApiFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    public const string AdminUser = "testadmin";
    public const string AdminPassword = "Test-Password-123";

    private readonly string _uploads = Path.Combine(Path.GetTempPath(), "am-test-uploads-" + Guid.NewGuid().ToString("N"));

    /// <summary>
    /// AM_TEST_CONNECTION env var, otherwise the API project's user-secrets connection string
    /// pointed at a separate "LionMoter_Test" database. No passwords live in source control.
    /// </summary>
    public static string ConnectionString { get; } = ResolveConnectionString();

    private static string ResolveConnectionString()
    {
        var fromEnv = Environment.GetEnvironmentVariable("AM_TEST_CONNECTION");
        if (!string.IsNullOrWhiteSpace(fromEnv)) return fromEnv;
        var cfg = new ConfigurationBuilder().AddUserSecrets<Program>(optional: true).Build();
        var cs = cfg.GetConnectionString("Default")
                 ?? throw new InvalidOperationException("Set AM_TEST_CONNECTION or the API's user-secret ConnectionStrings:Default.");
        return new Npgsql.NpgsqlConnectionStringBuilder(cs) { Database = "LionMoter_Test" }.ConnectionString;
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        // UseSetting applies before Program.cs reads configuration (unlike ConfigureAppConfiguration).
        var settings = new Dictionary<string, string>
        {
            ["ConnectionStrings:Default"] = ConnectionString,
            ["SeedAdmin:UserName"] = AdminUser,
            ["SeedAdmin:Email"] = "test@example.com",
            ["SeedAdmin:Password"] = AdminPassword,
            ["Seed:DemoData"] = "false",
            ["Storage:UploadsPath"] = _uploads,
            ["RateLimits:LoginPerMinute"] = "1000",
            ["RateLimits:EnquiriesPer10Minutes"] = "1000",
        };
        foreach (var (k, v) in settings) builder.UseSetting(k, v);
    }

    public async Task InitializeAsync()
    {
        // Fresh database for every test run.
        var options = new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(ConnectionString).Options;
        await using var db = new AppDbContext(options);
        await db.Database.EnsureDeletedAsync();
        _ = Server; // starts the host -> migrations + seed
    }

    public new async Task DisposeAsync()
    {
        await base.DisposeAsync();
        try { Directory.Delete(_uploads, true); } catch { /* ignore */ }
    }

    public HttpClient Anonymous() => CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });

    public async Task<HttpClient> AdminAsync()
    {
        var c = CreateClient(new WebApplicationFactoryClientOptions { HandleCookies = true });
        c.DefaultRequestHeaders.Add("X-Requested-With", "XMLHttpRequest");
        var res = await c.PostAsJsonAsync("/api/admin/auth/login", new { userName = AdminUser, password = AdminPassword });
        res.EnsureSuccessStatusCode();
        return c;
    }

    public T WithDb<T>(Func<AppDbContext, T> fn)
    {
        using var scope = Services.CreateScope();
        return fn(scope.ServiceProvider.GetRequiredService<AppDbContext>());
    }
}

[CollectionDefinition("api")]
public class ApiCollection : ICollectionFixture<ApiFactory>;
