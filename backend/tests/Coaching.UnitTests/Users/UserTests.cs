using Coaching.Domain.Users;

namespace Coaching.UnitTests.Users;

public class UserTests
{
    private static readonly DateTimeOffset Now = new(2026, 12, 5, 10, 0, 0, TimeSpan.Zero);
    private static readonly TimeSpan Lockout = TimeSpan.FromMinutes(15);

    [Fact]
    public void Create_normalizes_phone_and_email()
    {
        var user = User.Create(" Aman Gupta ", "+91 90000-00003", UserRole.Student, " Aman@Example.COM ");

        Assert.Equal("Aman Gupta", user.FullName);
        Assert.Equal("9000000003", user.Phone);
        Assert.Equal("aman@example.com", user.Email);
        Assert.True(user.IsActive);
    }

    [Fact]
    public void Create_rejects_invalid_phone() =>
        Assert.Throws<ArgumentException>(() => User.Create("Test", "12345", UserRole.Student));

    [Fact]
    public void Locks_out_after_max_failed_attempts()
    {
        var user = User.Create("Test", "9000000001", UserRole.Owner);

        for (var i = 0; i < 4; i++) user.RecordFailedLogin(Now, maxAttempts: 5, Lockout);
        Assert.False(user.IsLockedOut(Now));

        user.RecordFailedLogin(Now, maxAttempts: 5, Lockout);
        Assert.True(user.IsLockedOut(Now));
        Assert.True(user.IsLockedOut(Now.AddMinutes(14)));
        Assert.False(user.IsLockedOut(Now.AddMinutes(15))); // lock khatam
    }

    [Fact]
    public void Successful_login_resets_failures()
    {
        var user = User.Create("Test", "9000000001", UserRole.Owner);
        user.RecordFailedLogin(Now, 5, Lockout);
        user.RecordFailedLogin(Now, 5, Lockout);

        user.RecordSuccessfulLogin(Now);

        Assert.Equal(0, user.FailedLoginCount);
        Assert.Null(user.LockoutUntil);
        Assert.Equal(Now, user.LastLoginAt);
    }
}
