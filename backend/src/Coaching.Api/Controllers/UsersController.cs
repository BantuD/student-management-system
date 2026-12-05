using Coaching.Infrastructure.Persistence;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace Coaching.Api.Controllers;

public sealed record UserListItem(Guid Id, string FullName, string Phone, string Role, bool IsActive);

[ApiController]
[Route("api/users")]
[Authorize(Roles = "Owner,Staff")]
public sealed class UsersController(AppDbContext db) : ControllerBase
{
    /// <summary>
    /// GET /api/users - is coaching ke saare users.
    /// Dhyan do: yahan kahin "WHERE tenant_id" nahi likha. Query filter (+ RLS) khud lagata hai.
    /// </summary>
    [HttpGet]
    public async Task<List<UserListItem>> List(CancellationToken ct) =>
        await db.Users
            .OrderBy(u => u.Role).ThenBy(u => u.FullName)
            .Select(u => new UserListItem(u.Id, u.FullName, u.Phone, u.Role.ToString(), u.IsActive))
            .ToListAsync(ct);
}
