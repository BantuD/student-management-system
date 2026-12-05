using Coaching.Domain.Platform;
using Microsoft.EntityFrameworkCore;

namespace Coaching.Infrastructure.Persistence;

/// <summary>Sirf Development me: test karne ke liye 2 demo coachings.</summary>
public static class DevDataSeeder
{
    public static async Task SeedAsync(AppDbContext db, CancellationToken ct = default)
    {
        if (await db.Tenants.AnyAsync(ct)) return;

        var abc = Tenant.Create("ABC Classes", "abc", themeColor: "#1E40AF");
        abc.Activate();

        var xyz = Tenant.Create("XYZ Academy", "xyz", themeColor: "#047857");
        xyz.Suspend(); // suspended tenant ka behaviour test karne ke liye

        db.Tenants.AddRange(abc, xyz);
        await db.SaveChangesAsync(ct);
    }
}
