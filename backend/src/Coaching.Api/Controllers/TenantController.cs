using Coaching.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Mvc;

namespace Coaching.Api.Controllers;

public sealed record TenantConfigResponse(string Name, string Subdomain, string? LogoUrl, string? ThemeColor);

[ApiController]
[Route("api/tenant")]
public sealed class TenantController(ITenantContext tenantContext) : ControllerBase
{
    /// <summary>
    /// Angular app start hote hi ye call karega: logo, naam, theme color.
    /// Public hai (login se pehle chahiye), isliye sirf branding deta hai, koi private data nahi.
    /// </summary>
    [HttpGet("config")]
    public ActionResult<TenantConfigResponse> GetConfig()
    {
        if (tenantContext.Tenant is not { } t)
            return Problem(statusCode: StatusCodes.Status400BadRequest,
                title: "No coaching in this request",
                detail: "Open this through a coaching's subdomain, e.g. abc.localhost.");

        return new TenantConfigResponse(t.Name, t.Subdomain, t.LogoUrl, t.ThemeColor);
    }
}
