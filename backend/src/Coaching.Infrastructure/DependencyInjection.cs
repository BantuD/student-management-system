using Coaching.Infrastructure.Persistence;
using Coaching.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Coaching.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, string connectionString, Action<TenancyOptions>? configureTenancy = null)
    {
        services.AddDbContext<AppDbContext>(options =>
            options
                .UseNpgsql(connectionString)
                // C# me StudentId -> Postgres me student_id (raw SQL aur RLS policies likhna aasaan)
                .UseSnakeCaseNamingConvention());

        // Tenancy
        services.AddMemoryCache();
        services.AddOptions<TenancyOptions>().Configure(o => configureTenancy?.Invoke(o));
        services.AddScoped<TenantResolver>();
        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());

        return services;
    }
}
