using Coaching.Domain.Common;
using Coaching.Domain.Users;
using Coaching.Infrastructure.Persistence;
using Coaching.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Coaching.IntegrationTests;

/// <summary>
/// Saabit karta hai ki ek coaching doosri coaching ka data na dekh sake, na likh sake -
/// app ke filter ke saath bhi, aur filter hata dene par bhi (RLS).
/// </summary>
[Collection(DatabaseCollection.Name)]
public sealed class TenantIsolationTests(DatabaseFixture fixture)
{
    /// <summary>
    /// Naya DbContext + transaction + 2 test coachings. Context (tenant/system) connection khulne se PEHLE set hota hai,
    /// kyunki interceptor settings connection open par hi bhejta hai. Test ke end me dispose = rollback.
    /// </summary>
    private async Task<(AppDbContext Db, TwoTenants Data)> StartAsync(Action<TenantContext, TwoTenants>? configure = null)
    {
        var data = TwoTenants.New();
        var context = new TenantContext();
        configure?.Invoke(context, data);

        var db = fixture.CreateContext(context);
        await db.Database.OpenConnectionAsync();
        await db.Database.BeginTransactionAsync();
        await TestData.SeedAsync(db, data);
        return (db, data);
    }
    [Fact]
    public async Task Query_filter_returns_only_current_coaching_users()
    {
        var (db, data) = await StartAsync((ctx, ids) => ctx.Set(ids.InfoA));
        await using var _ = db;

        var users = await db.Users.ToListAsync();

        Assert.Single(users);
        Assert.Equal(data.UserA, users[0].Id);
    }

    [Fact]
    public async Task Rls_hides_other_coaching_even_without_query_filter()
    {
        // Ye "developer ne galti se filter hata diya" wala case hai
        var (db, data) = await StartAsync((ctx, ids) => ctx.Set(ids.InfoA));
        await using var _ = db;

        var users = await db.Users.IgnoreQueryFilters([AppDbContext.TenantFilter]).ToListAsync();

        Assert.Single(users);
        Assert.Equal(data.UserA, users[0].Id);
    }

    [Fact]
    public async Task Rls_hides_other_coaching_from_raw_sql()
    {
        var (db, data) = await StartAsync((ctx, ids) => ctx.Set(ids.InfoA));
        await using var _ = db;

        var visibleTenantIds = await db.Database
            .SqlQuery<Guid>($"SELECT tenant_id AS \"Value\" FROM users")
            .ToListAsync();

        Assert.All(visibleTenantIds, id => Assert.Equal(data.A, id));
        Assert.DoesNotContain(data.B, visibleTenantIds);
    }

    [Fact]
    public async Task No_tenant_and_not_system_sees_nothing()
    {
        // Fail closed: tenant set karna bhool gaye to bhi data leak nahi
        var (db, _) = await StartAsync();
        await using var __ = db;

        var count = await db.Users.IgnoreQueryFilters([AppDbContext.TenantFilter]).CountAsync();

        Assert.Equal(0, count);
    }

    [Fact]
    public async Task Rls_blocks_inserting_a_row_for_another_coaching()
    {
        var (db, data) = await StartAsync((ctx, ids) => ctx.Set(ids.InfoA));
        await using var _ = db;

        var ex = await Assert.ThrowsAsync<PostgresException>(() =>
            TestData.InsertUserAsync(db, Guid.CreateVersion7(), data.B));

        Assert.Equal(PostgresErrorCodes.InsufficientPrivilege, ex.SqlState); // "violates row-level security policy"
    }

    [Fact]
    public async Task SaveChanges_assigns_current_tenant_to_new_rows()
    {
        var (db, data) = await StartAsync((ctx, ids) => ctx.Set(ids.InfoA));
        await using var _ = db;

        var user = User.Create("New Student", "9111111111", UserRole.Student);
        user.SetPasswordHash("not-a-real-hash");
        db.Users.Add(user);
        await db.SaveChangesAsync();

        Assert.Equal(data.A, user.TenantId);
    }

    [Fact]
    public async Task SaveChanges_blocks_writing_for_another_coaching()
    {
        var (db, data) = await StartAsync((ctx, ids) => ctx.Set(ids.InfoA));
        await using var _ = db;

        var user = User.Create("Intruder", "9222222222", UserRole.Student);
        user.SetPasswordHash("not-a-real-hash");
        user.TenantId = data.B;
        db.Users.Add(user);

        await Assert.ThrowsAsync<InvalidOperationException>(() => db.SaveChangesAsync());
    }

    [Fact]
    public async Task Same_phone_is_allowed_in_different_coachings()
    {
        // Seed me A aur B dono ke user ka phone 9000000001 hai - unique index (tenant_id, phone) hai, sirf phone nahi
        var (db, ids) = await StartAsync((ctx, _) => ctx.UseSystemContext());
        await using var _ = db;

        var phones = await db.Users.IgnoreQueryFilters([AppDbContext.TenantFilter])
            .Where(u => u.TenantId == ids.A || u.TenantId == ids.B)
            .Select(u => u.Phone).ToListAsync();

        Assert.Equal(["9000000001", "9000000001"], phones);
    }

    [Fact]
    public async Task Every_tenant_table_has_forced_rls_and_policy()
    {
        // Safety net: koi nayi ITenantEntity table banaye aur migration me EnableTenantRls bhool jaye -> ye test fail
        var system = new TenantContext();
        system.UseSystemContext();
        await using var db = fixture.CreateContext(system);

        var tenantTables = db.Model.GetEntityTypes()
            .Where(t => typeof(ITenantEntity).IsAssignableFrom(t.ClrType))
            .Select(t => t.GetTableName()!)
            .ToList();
        Assert.NotEmpty(tenantTables);

        foreach (var table in tenantTables)
        {
            var row = await db.Database.SqlQuery<RlsStatus>($"""
                SELECT c.relrowsecurity AS enabled,
                       c.relforcerowsecurity AS forced,
                       EXISTS (SELECT 1 FROM pg_policies p
                               WHERE p.tablename = c.relname AND p.policyname = 'tenant_isolation') AS has_policy
                FROM pg_class c
                WHERE c.relname = {table} AND c.relkind = 'r'
                """).SingleAsync();

            Assert.True(row.Enabled, $"RLS not enabled on {table}");
            Assert.True(row.Forced, $"RLS not forced on {table}");
            Assert.True(row.HasPolicy, $"tenant_isolation policy missing on {table}");
        }
    }

    private sealed record RlsStatus(bool Enabled, bool Forced, bool HasPolicy);
}
