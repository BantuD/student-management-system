using Coaching.Domain.Platform;

namespace Coaching.Infrastructure.Tenancy;

/// <summary>Request ki coaching ka halka snapshot (cache me yahi rakha jata hai, EF entity nahi).</summary>
public sealed record TenantInfo(Guid Id, string Name, string Subdomain, TenantStatus Status, string? LogoUrl, string? ThemeColor);

/// <summary>"Ye request kis coaching ki hai?" Poore app me isi se poocho.</summary>
public interface ITenantContext
{
    TenantInfo? Tenant { get; }
    bool HasTenant { get; }

    /// <summary>Tenant na ho to exception: tenant-wala code galti se platform request par na chale.</summary>
    Guid TenantId { get; }
}

/// <summary>Scoped: har HTTP request ka apna object. Middleware isme tenant set karta hai.</summary>
public sealed class TenantContext : ITenantContext
{
    public TenantInfo? Tenant { get; private set; }
    public bool HasTenant => Tenant is not null;
    public Guid TenantId => Tenant?.Id ?? throw new InvalidOperationException("This request has no tenant.");

    public void Set(TenantInfo tenant)
    {
        if (Tenant is not null)
            throw new InvalidOperationException("Tenant is already set for this request.");
        Tenant = tenant;
    }
}
