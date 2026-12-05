using Coaching.Domain.Users;
using Coaching.Infrastructure.Persistence;
using Coaching.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace Coaching.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddInfrastructure(
        this IServiceCollection services, string connectionString, Action<TenancyOptions>? configureTenancy = null)
    {
        // Tenancy (scoped = har request ka apna)
        services.AddMemoryCache();
        services.AddOptions<TenancyOptions>().Configure(o => configureTenancy?.Invoke(o));
        services.AddScoped<TenantResolver>();
        services.AddScoped<TenantContext>();
        services.AddScoped<ITenantContext>(sp => sp.GetRequiredService<TenantContext>());
        services.AddScoped<TenantSessionInterceptor>();

        services.AddDbContext<AppDbContext>((sp, options) =>
            options
                .UseNpgsql(connectionString)
                // C# me StudentId -> Postgres me student_id (raw SQL aur RLS policies likhna aasaan)
                .UseSnakeCaseNamingConvention()
                // Har connection par app.tenant_id / app.bypass_rls set karta hai (RLS ke liye)
                .AddInterceptors(sp.GetRequiredService<TenantSessionInterceptor>()));

        // ASP.NET Core Identity ka password hasher (PBKDF2, salt, versioned format)
        services.AddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();

        return services;
    }
}
