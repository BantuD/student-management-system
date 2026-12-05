namespace Coaching.Domain.Common;

/// <summary>
/// Jo bhi table kisi ek coaching (tenant) ka data rakhti hai, uski entity ye interface lagayegi.
/// Isi ke basis par EF Core query filter aur Postgres RLS lagenge (Step 3).
/// </summary>
public interface ITenantEntity
{
    Guid TenantId { get; set; }
}
