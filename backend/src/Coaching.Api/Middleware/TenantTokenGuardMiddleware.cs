using Coaching.Api.Auth;
using Coaching.Infrastructure.Tenancy;

namespace Coaching.Api.Middleware;

/// <summary>
/// Login ke baad: token kis coaching ka hai vs request kis coaching ke subdomain par aayi.
/// ABC Classes ka token leke pqr.yourapp.com par request = 403.
/// (Bina iske, token chura kar ya galti se doosri coaching ke subdomain par bhejne se confusion ho sakta tha.)
/// </summary>
public sealed class TenantTokenGuardMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, ITenantContext tenantContext)
    {
        if (context.User.Identity?.IsAuthenticated == true)
        {
            var tokenTenant = context.User.FindFirst(AppClaims.TenantId)?.Value;

            if (tokenTenant is not null &&
                (!tenantContext.HasTenant || tokenTenant != tenantContext.TenantId.ToString()))
            {
                await Results.Problem(statusCode: StatusCodes.Status403Forbidden,
                    title: "Wrong coaching",
                    detail: "This login token does not belong to this coaching.").ExecuteAsync(context);
                return;
            }
        }

        await next(context);
    }
}
