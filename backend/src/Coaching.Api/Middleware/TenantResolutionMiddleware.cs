using Coaching.Domain.Platform;
using Coaching.Infrastructure.Tenancy;
using Microsoft.Extensions.Options;

namespace Coaching.Api.Middleware;

/// <summary>
/// Har request par: Host header -> subdomain -> tenant -> TenantContext me set.
///   abc.localhost       -> ABC Classes (tenant request)
///   localhost, admin.*  -> koi tenant nahi (platform request)
///   unknown.localhost   -> 404
///   suspended tenant    -> 403
/// </summary>
public sealed class TenantResolutionMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(
        HttpContext context, TenantResolver resolver, TenantContext tenantContext, IOptions<TenancyOptions> options)
    {
        var subdomain = SubdomainParser.Extract(context.Request.Host.Host, options.Value.RootDomains);

        if (subdomain is null || Tenant.IsReserved(subdomain))
        {
            await next(context);
            return;
        }

        var tenant = await resolver.FindBySubdomainAsync(subdomain, context.RequestAborted);

        if (tenant is null)
        {
            await Results.Problem(statusCode: StatusCodes.Status404NotFound,
                title: "Coaching not found",
                detail: $"No coaching is registered at '{subdomain}'.").ExecuteAsync(context);
            return;
        }

        if (tenant.Status == TenantStatus.Suspended)
        {
            await Results.Problem(statusCode: StatusCodes.Status403Forbidden,
                title: "Coaching suspended",
                detail: "This coaching's account is suspended. Please contact support.").ExecuteAsync(context);
            return;
        }

        tenantContext.Set(tenant);
        await next(context);
    }
}
