using Coaching.Domain.Platform;
using Coaching.Domain.Users;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace Coaching.Infrastructure.Persistence;

/// <summary>
/// Sirf Development me, System context ke andar chalta hai. Har cheez "agar nahi hai to banao",
/// isliye har startup par chalana safe hai.
///
///   abc (ABC Classes, Active)    : Owner 9000000001, Teacher 9000000002, Student 9000000003
///   pqr (PQR Institute, Active)  : Owner 9000000001  <- wahi phone, alag coaching (per-tenant unique)
///   xyz (XYZ Academy, Suspended)
/// Password: Owner@123 / Teacher@123 / Student@123
/// </summary>
public static class DevDataSeeder
{
    public static async Task SeedAsync(AppDbContext db, IPasswordHasher<User> hasher, CancellationToken ct = default)
    {
        var abc = await EnsureTenantAsync(db, "ABC Classes", "abc", "#1E40AF", TenantStatus.Active, ct);
        await EnsureTenantAsync(db, "XYZ Academy", "xyz", "#047857", TenantStatus.Suspended, ct);
        var pqr = await EnsureTenantAsync(db, "PQR Institute", "pqr", "#B45309", TenantStatus.Active, ct);

        await EnsureUserAsync(db, hasher, abc, "Ramesh Sharma", "9000000001", UserRole.Owner, "Owner@123", ct);
        await EnsureUserAsync(db, hasher, abc, "Sunita Verma", "9000000002", UserRole.Teacher, "Teacher@123", ct);
        await EnsureUserAsync(db, hasher, abc, "Aman Gupta", "9000000003", UserRole.Student, "Student@123", ct);
        await EnsureUserAsync(db, hasher, pqr, "Priya Singh", "9000000001", UserRole.Owner, "Owner@123", ct);

        await db.SaveChangesAsync(ct);
    }

    private static async Task<Tenant> EnsureTenantAsync(
        AppDbContext db, string name, string subdomain, string themeColor, TenantStatus status, CancellationToken ct)
    {
        var tenant = await db.Tenants.FirstOrDefaultAsync(t => t.Subdomain == subdomain, ct);
        if (tenant is not null) return tenant;

        tenant = Tenant.Create(name, subdomain, themeColor);
        if (status == TenantStatus.Active) tenant.Activate();
        if (status == TenantStatus.Suspended) tenant.Suspend();
        db.Tenants.Add(tenant);
        return tenant;
    }

    private static async Task EnsureUserAsync(AppDbContext db, IPasswordHasher<User> hasher, Tenant tenant,
        string fullName, string phone, UserRole role, string password, CancellationToken ct)
    {
        // System context me tenant filter sab chhupa deta hai (CurrentTenantId = Empty),
        // isliye platform/seeding code ko filter jaan-boojh kar hatana padta hai.
        var exists = await db.Users
            .IgnoreQueryFilters([AppDbContext.TenantFilter])
            .AnyAsync(u => u.TenantId == tenant.Id && u.Phone == phone, ct);
        if (exists) return;

        var user = User.Create(fullName, phone, role);
        user.TenantId = tenant.Id;
        user.SetPasswordHash(hasher.HashPassword(user, password));
        db.Users.Add(user);
    }
}
