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

    /// <summary>
    /// System mode: seeding, background jobs, super admin ke platform kaam.
    /// Sirf isi mode me RLS bypass hota hai. Na tenant, na system = database kuch nahi dikhata (fail closed).
    /// </summary>
    bool IsSystem { get; }
}

/// <summary>Scoped: har HTTP request ka apna object. Middleware isme tenant set karta hai.</summary>
public sealed class TenantContext : ITenantContext
{
    public TenantInfo? Tenant { get; private set; }
    public bool HasTenant => Tenant is not null;
    public Guid TenantId => Tenant?.Id ?? throw new InvalidOperationException("This request has no tenant.");
    public bool IsSystem { get; private set; }

    public void Set(TenantInfo tenant)
    {
        if (Tenant is not null)
            throw new InvalidOperationException("Tenant is already set for this request.");
        if (IsSystem)
            throw new InvalidOperationException("Cannot set a tenant on a system context.");
        Tenant = tenant;
    }

    /// <summary>Jaan-boojh kar, sirf trusted code (seeder, jobs, platform admin) me call karo.</summary>
    public void UseSystemContext()
    {
        if (Tenant is not null)
            throw new InvalidOperationException("Cannot switch a tenant request to system context.");
        IsSystem = true;
    }
}
