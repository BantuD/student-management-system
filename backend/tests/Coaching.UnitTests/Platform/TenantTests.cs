using Coaching.Domain.Platform;

namespace Coaching.UnitTests.Platform;

public class TenantTests
{
    [Fact]
    public void Create_normalizes_and_starts_as_trial()
    {
        var tenant = Tenant.Create("  ABC Classes ", "  ABC-Classes ");

        Assert.Equal("ABC Classes", tenant.Name);
        Assert.Equal("abc-classes", tenant.Subdomain);
        Assert.Equal(TenantStatus.Trial, tenant.Status);
        Assert.NotEqual(Guid.Empty, tenant.Id);
    }

    [Theory]
    [InlineData("ab")]          // bahut chhota
    [InlineData("-abc")]        // hyphen se shuru
    [InlineData("abc-")]        // hyphen par khatam
    [InlineData("ab--c")]       // double hyphen
    [InlineData("ab_c")]        // underscore DNS me allowed nahi
    [InlineData("a.bc")]        // dot nahi
    [InlineData("")]
    public void Create_rejects_invalid_subdomain(string subdomain) =>
        Assert.Throws<ArgumentException>(() => Tenant.Create("Test", subdomain));

    [Theory]
    [InlineData("admin")]
    [InlineData("WWW")]
    [InlineData("api")]
    public void Create_rejects_reserved_subdomain(string subdomain) =>
        Assert.Throws<ArgumentException>(() => Tenant.Create("Test", subdomain));

    [Fact]
    public void Create_rejects_empty_name() =>
        Assert.Throws<ArgumentException>(() => Tenant.Create(" ", "abc"));

    [Fact]
    public void Suspend_and_activate_change_status()
    {
        var tenant = Tenant.Create("Test", "test");
        tenant.Suspend();
        Assert.Equal(TenantStatus.Suspended, tenant.Status);
        tenant.Activate();
        Assert.Equal(TenantStatus.Active, tenant.Status);
    }
}
