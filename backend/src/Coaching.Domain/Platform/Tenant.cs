using System.Text.RegularExpressions;
using Coaching.Domain.Common;

namespace Coaching.Domain.Platform;

/// <summary>
/// Ek coaching = ek tenant. Ye PLATFORM table hai, isliye ye khud ITenantEntity nahi hai.
/// </summary>
public sealed partial class Tenant : BaseEntity
{
    /// <summary>Ye subdomains platform ke apne hain; koi coaching inhe nahi le sakti.</summary>
    public static readonly IReadOnlySet<string> ReservedSubdomains =
        new HashSet<string>(StringComparer.OrdinalIgnoreCase) { "admin", "www", "api", "app", "mail", "support" };

    public string Name { get; private set; } = null!;
    public string Subdomain { get; private set; } = null!;
    public TenantStatus Status { get; private set; }
    public string? LogoUrl { get; private set; }
    public string? ThemeColor { get; private set; }

    private Tenant() { } // EF Core ke liye

    public static Tenant Create(string name, string subdomain, string? themeColor = null)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new ArgumentException("Tenant name is required.", nameof(name));

        var normalized = NormalizeSubdomain(subdomain);
        if (!IsValidSubdomain(normalized))
            throw new ArgumentException(
                "Subdomain must be 3-63 chars: lowercase letters, digits and single hyphens, not starting/ending with a hyphen.",
                nameof(subdomain));
        if (IsReserved(normalized))
            throw new ArgumentException($"Subdomain '{normalized}' is reserved.", nameof(subdomain));

        return new Tenant
        {
            Name = name.Trim(),
            Subdomain = normalized,
            Status = TenantStatus.Trial,
            ThemeColor = themeColor
        };
    }

    public void Activate() => Status = TenantStatus.Active;
    public void Suspend() => Status = TenantStatus.Suspended;

    public static string NormalizeSubdomain(string subdomain) => (subdomain ?? "").Trim().ToLowerInvariant();
    public static bool IsReserved(string subdomain) => ReservedSubdomains.Contains(subdomain);
    public static bool IsValidSubdomain(string subdomain) => SubdomainRegex().IsMatch(subdomain);

    // 3-63 characters, a-z 0-9, beech me single hyphen allowed (DNS label rules)
    [GeneratedRegex("^(?=.{3,63}$)[a-z0-9]+(-[a-z0-9]+)*$")]
    private static partial Regex SubdomainRegex();
}
