namespace Coaching.Infrastructure.Tenancy;

public sealed class TenancyOptions
{
    public const string SectionName = "Tenancy";

    /// <summary>
    /// appsettings se aata hai. Local: ["localhost"], production: ["yourapp.com"].
    /// Default khaali hai, kyunki config binder array me default values ke upar naye values JOD deta hai, replace nahi karta.
    /// </summary>
    public string[] RootDomains { get; set; } = [];

    /// <summary>Tenant ki details kitni der cache me rahein (har request par DB na jaana pade).</summary>
    public int CacheMinutes { get; set; } = 5;
}
