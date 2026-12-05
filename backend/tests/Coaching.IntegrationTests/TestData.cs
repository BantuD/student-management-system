using Coaching.Domain.Platform;
using Coaching.Infrastructure.Persistence;
using Coaching.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace Coaching.IntegrationTests;

/// <summary>Do test coachings (A, B), har ek me ek user (dono ka phone 9000000001).</summary>
public sealed record TwoTenants(Guid A, Guid B, Guid UserA, Guid UserB)
{
    public static TwoTenants New() =>
        new(Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7(), Guid.CreateVersion7());

    public TenantInfo InfoA => new(A, "Test A", "test-a", TenantStatus.Active, null, null);
    public TenantInfo InfoB => new(B, "Test B", "test-b", TenantStatus.Active, null, null);
}

public static class TestData
{
    /// <summary>
    /// Raw SQL se data daalta hai, transaction-local bypass ke saath (set_config(..., true)).
    /// Transaction khatam -> bypass bhi khatam; interceptor wali session settings phir lagu.
    /// </summary>
    public static async Task SeedAsync(AppDbContext db, TwoTenants ids)
    {
        // GUID v7 ke shuru ke hisse time hote hain; random hissa end me hai
        var subA = "t-" + ids.A.ToString("N")[^12..];
        var subB = "t-" + ids.B.ToString("N")[^12..];

        // Pehle wali value yaad rakho: 'off' (tenant context) ya 'on' (system context).
        // Seed ke baad wahi wapas lagao - seedha 'off' lagane se system context ka bypass bhi band ho jata.
        var previous = await db.Database
            .SqlQuery<string>($"SELECT current_setting('app.bypass_rls', true) AS \"Value\"")
            .SingleAsync() ?? "off";

        await db.Database.ExecuteSqlAsync($"SELECT set_config('app.bypass_rls', 'on', true)");
        await db.Database.ExecuteSqlAsync(
            $"INSERT INTO tenants (id, name, subdomain, status, created_at) VALUES ({ids.A}, 'Test A', {subA}, 'Active', now()), ({ids.B}, 'Test B', {subB}, 'Active', now())");
        await InsertUserAsync(db, ids.UserA, ids.A);
        await InsertUserAsync(db, ids.UserB, ids.B);
        await db.Database.ExecuteSqlAsync($"SELECT set_config('app.bypass_rls', {previous}, true)");
    }

    public static Task<int> InsertUserAsync(AppDbContext db, Guid userId, Guid tenantId) =>
        db.Database.ExecuteSqlAsync(
            $"""
             INSERT INTO users (id, tenant_id, full_name, phone, role, password_hash, is_active, failed_login_count, created_at)
             VALUES ({userId}, {tenantId}, 'Test User', '9000000001', 'Student', 'not-a-real-hash', true, 0, now())
             """);
}
