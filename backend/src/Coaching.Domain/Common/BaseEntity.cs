namespace Coaching.Domain.Common;

/// <summary>Har table ki common fields.</summary>
public abstract class BaseEntity
{
    // Version 7 GUID time-ordered hota hai, isliye index random GUID se zyada fast rehta hai.
    public Guid Id { get; set; } = Guid.CreateVersion7();

    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}
