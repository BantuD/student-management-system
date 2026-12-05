namespace Coaching.Api.Auth;

/// <summary>JWT ke andar ke claim names. Chhote, standard naam (sub, name, role) + hamara tenant_id.</summary>
public static class AppClaims
{
    public const string Subject = "sub";        // user id
    public const string Name = "name";
    public const string Role = "role";
    public const string TenantId = "tenant_id";
}
