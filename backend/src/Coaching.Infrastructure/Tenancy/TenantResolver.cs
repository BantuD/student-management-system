using Coaching.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Options;

namespace Coaching.Infrastructure.Tenancy;

/// <summary>Subdomain -> TenantInfo. Pehle memory cache, nahi mila to database.</summary>
public sealed class TenantResolver(AppDbContext db, IMemoryCache cache, IOptions<TenancyOptions> options)
{
    public async Task<TenantInfo?> FindBySubdomainAsync(string subdomain, CancellationToken ct)
    {
        var key = CacheKey(subdomain);
        if (cache.TryGetValue(key, out TenantInfo? cached))
            return cached;

        var tenant = await db.Tenants
            .AsNoTracking()
            .Where(t => t.Subdomain == subdomain)
            .Select(t => new TenantInfo(t.Id, t.Name, t.Subdomain, t.Status, t.LogoUrl, t.ThemeColor))
            .FirstOrDefaultAsync(ct);

        // "Nahi mila" bhi thodi der cache karo, taaki galat subdomains se DB par baar-baar hit na ho
        var ttl = tenant is null ? TimeSpan.FromMinutes(1) : TimeSpan.FromMinutes(options.Value.CacheMinutes);
        cache.Set(key, tenant, ttl);
        return tenant;
    }

    /// <summary>Tenant update/suspend hone par call karo, taaki purani details cache me na rahein.</summary>
    public void Invalidate(string subdomain) => cache.Remove(CacheKey(subdomain));

    private static string CacheKey(string subdomain) => $"tenant:{subdomain}";
}
