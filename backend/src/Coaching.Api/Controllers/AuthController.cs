using System.ComponentModel.DataAnnotations;
using Coaching.Api.Auth;
using Coaching.Domain.Common;
using Coaching.Domain.Users;
using Coaching.Infrastructure.Persistence;
using Coaching.Infrastructure.Tenancy;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Coaching.Api.Controllers;

public sealed record LoginRequest([Required] string Phone, [Required] string Password);
public sealed record UserSummary(Guid Id, string FullName, string Role);
public sealed record LoginResponse(string AccessToken, DateTimeOffset ExpiresAt, UserSummary User);
public sealed record MeResponse(Guid UserId, string FullName, string Role, string Coaching);

[ApiController]
[Route("api/auth")]
public sealed class AuthController(
    AppDbContext db,
    ITenantContext tenantContext,
    IPasswordHasher<User> passwordHasher,
    JwtTokenService tokenService,
    TimeProvider time) : ControllerBase
{
    private const int MaxFailedAttempts = 5;
    private static readonly TimeSpan LockoutDuration = TimeSpan.FromMinutes(15);

    // User na mile tab bhi itna hi time lage jitna password check me lagta hai,
    // taaki response time se pata na chale ki ye phone number registered hai ya nahi.
    private static readonly Lazy<string> DummyHash = new(() => new PasswordHasher<User>().HashPassword(null!, "dummy"));

    /// <summary>
    /// POST /api/auth/login  (coaching ke subdomain par: abc.localhost)
    /// Phone sirf ISI coaching ke users me dhoondha jata hai - query filter khud tenant_id lagata hai.
    /// </summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request, CancellationToken ct)
    {
        if (!tenantContext.HasTenant)
            return Problem(statusCode: StatusCodes.Status400BadRequest, title: "No coaching in this request",
                detail: "Log in through your coaching's address, e.g. abc.localhost.");

        var phone = PhoneNumber.TryNormalize(request.Phone);
        var user = phone is null ? null : await db.Users.FirstOrDefaultAsync(u => u.Phone == phone, ct);
        var now = time.GetUtcNow();

        if (user is null || !user.IsActive)
        {
            passwordHasher.VerifyHashedPassword(null!, DummyHash.Value, request.Password);
            return InvalidCredentials();
        }

        if (user.IsLockedOut(now))
            return Problem(statusCode: StatusCodes.Status429TooManyRequests, title: "Account temporarily locked",
                detail: "Too many wrong passwords. Try again after some time.");

        var result = passwordHasher.VerifyHashedPassword(user, user.PasswordHash, request.Password);
        if (result == PasswordVerificationResult.Failed)
        {
            user.RecordFailedLogin(now, MaxFailedAttempts, LockoutDuration);
            await db.SaveChangesAsync(ct);
            return InvalidCredentials();
        }

        // Hashing algorithm upgrade hua ho to purana hash naye format me badal do
        if (result == PasswordVerificationResult.SuccessRehashNeeded)
            user.SetPasswordHash(passwordHasher.HashPassword(user, request.Password));

        user.RecordSuccessfulLogin(now);
        await db.SaveChangesAsync(ct);

        var (token, expiresAt) = tokenService.CreateAccessToken(user);
        return new LoginResponse(token, expiresAt, new UserSummary(user.Id, user.FullName, user.Role.ToString()));
    }

    /// <summary>GET /api/auth/me - token se current user. Angular refresh par isse user dobara lega.</summary>
    [HttpGet("me")]
    [Authorize]
    public ActionResult<MeResponse> Me() => new MeResponse(
        Guid.Parse(User.FindFirst(AppClaims.Subject)!.Value),
        User.FindFirst(AppClaims.Name)!.Value,
        User.FindFirst(AppClaims.Role)!.Value,
        tenantContext.Tenant!.Name);

    // Phone galat ho ya password - ek hi jawab, taaki koi number guess karke check na kar sake
    private ObjectResult InvalidCredentials() =>
        Problem(statusCode: StatusCodes.Status401Unauthorized, title: "Invalid phone or password");
}
