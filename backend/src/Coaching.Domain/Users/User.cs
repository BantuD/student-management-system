using Coaching.Domain.Common;

namespace Coaching.Domain.Users;

/// <summary>
/// Coaching ka user: Owner, Staff, Teacher ya Student.
/// ITenantEntity hai, isliye har user kisi ek coaching ka hota hai,
/// aur query filter + RLS doosri coaching ke users ko kabhi dikhne nahi denge.
/// </summary>
public sealed class User : BaseEntity, ITenantEntity
{
    public Guid TenantId { get; set; }

    public string FullName { get; private set; } = null!;

    /// <summary>Normalized 10-digit mobile. Sirf apni coaching ke andar unique.</summary>
    public string Phone { get; private set; } = null!;

    public string? Email { get; private set; }
    public UserRole Role { get; private set; }
    public string PasswordHash { get; private set; } = null!;
    public bool IsActive { get; private set; } = true;

    // Brute-force se bachav: baar-baar galat password -> kuch der ke liye account lock
    public int FailedLoginCount { get; private set; }
    public DateTimeOffset? LockoutUntil { get; private set; }
    public DateTimeOffset? LastLoginAt { get; private set; }

    private User() { } // EF Core ke liye

    public static User Create(string fullName, string phone, UserRole role, string? email = null)
    {
        if (string.IsNullOrWhiteSpace(fullName))
            throw new ArgumentException("Full name is required.", nameof(fullName));

        return new User
        {
            FullName = fullName.Trim(),
            Phone = PhoneNumber.Normalize(phone),
            Role = role,
            Email = string.IsNullOrWhiteSpace(email) ? null : email.Trim().ToLowerInvariant()
        };
    }

    public void SetPasswordHash(string passwordHash)
    {
        if (string.IsNullOrWhiteSpace(passwordHash))
            throw new ArgumentException("Password hash is required.", nameof(passwordHash));
        PasswordHash = passwordHash;
    }

    public bool IsLockedOut(DateTimeOffset now) => LockoutUntil is { } until && until > now;

    public void RecordFailedLogin(DateTimeOffset now, int maxAttempts, TimeSpan lockoutDuration)
    {
        FailedLoginCount++;
        if (FailedLoginCount >= maxAttempts)
        {
            LockoutUntil = now.Add(lockoutDuration);
            FailedLoginCount = 0; // lock khatam hone par phir se poore attempts milein
        }
    }

    public void RecordSuccessfulLogin(DateTimeOffset now)
    {
        FailedLoginCount = 0;
        LockoutUntil = null;
        LastLoginAt = now;
    }

    public void Deactivate() => IsActive = false;
    public void Activate() => IsActive = true;
}
