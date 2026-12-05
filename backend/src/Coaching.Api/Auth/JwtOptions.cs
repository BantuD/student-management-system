namespace Coaching.Api.Auth;

public sealed class JwtOptions
{
    public const string SectionName = "Jwt";

    public string Issuer { get; set; } = "coaching-api";
    public string Audience { get; set; } = "coaching-app";

    /// <summary>
    /// HMAC-SHA256 key, kam se kam 32 characters. Local: appsettings.Development.json.
    /// Production: Azure Key Vault / App Service setting (Jwt__SigningKey). Kabhi commit mat karna.
    /// </summary>
    public string SigningKey { get; set; } = "";

    public int AccessTokenMinutes { get; set; } = 60;

    public void Validate()
    {
        if (SigningKey.Length < 32)
            throw new InvalidOperationException("Jwt:SigningKey must be at least 32 characters. Set it in configuration.");
        if (AccessTokenMinutes is < 1 or > 24 * 60)
            throw new InvalidOperationException("Jwt:AccessTokenMinutes must be between 1 and 1440.");
    }
}
