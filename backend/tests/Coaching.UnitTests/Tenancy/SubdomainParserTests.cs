using Coaching.Infrastructure.Tenancy;

namespace Coaching.UnitTests.Tenancy;

public class SubdomainParserTests
{
    private static readonly string[] LocalRoots = ["localhost"];

    [Theory]
    [InlineData("abc.localhost", "abc")]
    [InlineData("ABC.LocalHost", "abc")]     // case-insensitive
    [InlineData("abc.localhost.", "abc")]    // trailing dot (FQDN)
    [InlineData("a.b.localhost", "a.b")]     // multi-level: lookup me fail hoga -> 404
    public void Extracts_subdomain(string host, string expected) =>
        Assert.Equal(expected, SubdomainParser.Extract(host, LocalRoots));

    [Theory]
    [InlineData("localhost")]                // root khud = platform
    [InlineData("127.0.0.1")]
    [InlineData("evil.com")]                 // anjaan domain
    [InlineData("abclocalhost")]             // "." ke bina suffix match nahi hona chahiye
    [InlineData("")]
    public void Returns_null_when_no_tenant_subdomain(string host) =>
        Assert.Null(SubdomainParser.Extract(host, LocalRoots));

    [Fact]
    public void Longest_root_domain_wins()
    {
        string[] roots = ["yourapp.com", "app.yourapp.com"];
        Assert.Equal("abc", SubdomainParser.Extract("abc.app.yourapp.com", roots));
        Assert.Equal("xyz", SubdomainParser.Extract("xyz.yourapp.com", roots));
    }
}
