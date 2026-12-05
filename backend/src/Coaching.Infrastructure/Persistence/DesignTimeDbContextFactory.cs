using Coaching.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Coaching.Infrastructure.Persistence;

/// <summary>
/// Sirf "dotnet ef migrations ..." commands ke liye. Isse EF tools ko poora API host start nahi karna padta.
/// Connection string: COACHING_DB env variable, warna local dev database.
/// </summary>
public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    private const string LocalDev =
        "Host=localhost;Port=5432;Database=coaching_dev;Username=coaching_app;Password=CoachingDev@2026";

    public AppDbContext CreateDbContext(string[] args)
    {
        var tenantContext = new TenantContext();
        tenantContext.UseSystemContext();

        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql(Environment.GetEnvironmentVariable("COACHING_DB") ?? LocalDev)
            .UseSnakeCaseNamingConvention()
            .Options;

        return new AppDbContext(options, tenantContext);
    }
}
