namespace Coaching.Infrastructure.Tenancy;

public static class SubdomainParser
{
    /// <summary>
    /// "abc.localhost" + roots ["localhost"]        -> "abc"
    /// "abc.yourapp.com" + roots ["yourapp.com"]    -> "abc"
    /// "yourapp.com" / "localhost" / "127.0.0.1"    -> null (koi subdomain nahi = platform request)
    /// </summary>
    public static string? Extract(string host, IEnumerable<string> rootDomains)
    {
        if (string.IsNullOrWhiteSpace(host)) return null;
        host = host.Trim().TrimEnd('.').ToLowerInvariant();

        // Lamba root pehle check karo, taaki "app.yourapp.com" jaisa root "yourapp.com" se pehle match ho
        foreach (var root in rootDomains.Select(r => r.Trim().ToLowerInvariant()).OrderByDescending(r => r.Length))
        {
            if (host == root) return null;
            if (host.EndsWith("." + root, StringComparison.Ordinal))
                return host[..^(root.Length + 1)];
        }

        return null; // Anjaan domain. Baad me custom domains (abcclasses.com) yahan handle honge.
    }
}
