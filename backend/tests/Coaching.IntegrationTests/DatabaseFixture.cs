using Coaching.Infrastructure.Persistence;
using Coaching.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace Coaching.IntegrationTests;

/// <summary>
/// Asli local Postgres (coaching_dev) se judta hai, pehle migrations lagata hai.
/// Har test apna kaam ek transaction me karke ROLLBACK karta hai - dev data nahi badalta.
/// Doosra database chahiye to COACHING_TEST_DB env variable set karo.
/// </summary>
public sealed class DatabaseFixture : IAsyncLifetime
{
    public string ConnectionString { get; } =
        Environment.GetEnvironmentVariable("COACHING_TEST_DB")
        ?? "Host=localhost;Port=5432;Database=coaching_dev;Username=coaching_app;Password=CoachingDev@2026";

    /// <summary>App jaisa hi DbContext: snake_case + RLS session interceptor.</summary>
    public AppDbContext CreateContext(TenantContext tenantContext) =>
        new(new DbContextOptionsBuilder<AppDbContext>()
                .UseNpgsql(ConnectionString)
                .UseSnakeCaseNamingConvention()
                .AddInterceptors(new TenantSessionInterceptor(tenantContext))
                .Options,
            tenantContext);

    public async Task InitializeAsync()
    {
        var system = new TenantContext();
        system.UseSystemContext();
        await using var db = CreateContext(system);
        await db.Database.MigrateAsync();
    }

    public Task DisposeAsync() => Task.CompletedTask;
}

[CollectionDefinition(Name)]
public sealed class DatabaseCollection : ICollectionFixture<DatabaseFixture>
{
    public const string Name = "database";
}
