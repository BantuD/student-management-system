using Coaching.Domain.Platform;
using Coaching.Infrastructure.Tenancy;

namespace Coaching.UnitTests.Tenancy;

public class TenantContextTests
{
    private static TenantInfo SampleTenant() =>
        new(Guid.CreateVersion7(), "ABC Classes", "abc", TenantStatus.Active, null, null);

    [Fact]
    public void TenantId_throws_when_no_tenant()
    {
        var context = new TenantContext();
        Assert.False(context.HasTenant);
        Assert.Throws<InvalidOperationException>(() => context.TenantId);
    }

    [Fact]
    public void Set_makes_tenant_available()
    {
        var context = new TenantContext();
        var tenant = SampleTenant();
        context.Set(tenant);

        Assert.True(context.HasTenant);
        Assert.Equal(tenant.Id, context.TenantId);
    }

    [Fact]
    public void Set_twice_throws()
    {
        var context = new TenantContext();
        context.Set(SampleTenant());
        Assert.Throws<InvalidOperationException>(() => context.Set(SampleTenant()));
    }

    [Fact]
    public void New_context_is_neither_tenant_nor_system()
    {
        var context = new TenantContext();
        Assert.False(context.HasTenant);
        Assert.False(context.IsSystem); // fail closed: RLS kuch nahi dikhayega
    }

    [Fact]
    public void System_context_cannot_get_a_tenant()
    {
        var context = new TenantContext();
        context.UseSystemContext();
        Assert.True(context.IsSystem);
        Assert.Throws<InvalidOperationException>(() => context.Set(SampleTenant()));
    }

    [Fact]
    public void Tenant_request_cannot_become_system()
    {
        var context = new TenantContext();
        context.Set(SampleTenant());
        Assert.Throws<InvalidOperationException>(() => context.UseSystemContext());
    }
}
