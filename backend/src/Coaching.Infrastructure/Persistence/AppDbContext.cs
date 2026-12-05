using System.Linq.Expressions;
using System.Reflection;
using Coaching.Domain.Common;
using Coaching.Domain.Platform;
using Coaching.Domain.Users;
using Coaching.Infrastructure.Tenancy;
using Microsoft.EntityFrameworkCore;

namespace Coaching.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options, ITenantContext tenantContext) : DbContext(options)
{
    /// <summary>Query filter ka naam. Platform code: query.IgnoreQueryFilters([AppDbContext.TenantFilter])</summary>
    public const string TenantFilter = "Tenant";

    // Platform tables (tenant_id nahi)
    public DbSet<Tenant> Tenants => Set<Tenant>();

    // Tenant tables (ITenantEntity)
    public DbSet<User> Users => Set<User>();

    /// <summary>
    /// Query filter isi property ko padhta hai. EF ise har query par parameter ki tarah naya padhta hai,
    /// isliye ek hi compiled model sab coachings ke liye chalta hai.
    /// Koi tenant nahi (platform/system) -> Guid.Empty -> filter kuch nahi lautata.
    /// </summary>
    internal Guid CurrentTenantId => tenantContext.Tenant?.Id ?? Guid.Empty;

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Har table ki configuration alag IEntityTypeConfiguration class me hai
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

        ApplyTenantQueryFilters(modelBuilder);
    }

    /// <summary>
    /// Layer 1 (application): har ITenantEntity par  e => e.TenantId == CurrentTenantId  filter.
    /// Nayi tenant table banao, bas ITenantEntity lagao - filter khud lag jayega.
    /// </summary>
    private void ApplyTenantQueryFilters(ModelBuilder modelBuilder)
    {
        var currentTenantId = typeof(AppDbContext).GetProperty(
            nameof(CurrentTenantId), BindingFlags.Instance | BindingFlags.NonPublic)!;

        foreach (var entityType in modelBuilder.Model.GetEntityTypes())
        {
            if (!typeof(ITenantEntity).IsAssignableFrom(entityType.ClrType)) continue;

            var entity = Expression.Parameter(entityType.ClrType, "e");
            var body = Expression.Equal(
                Expression.Property(entity, nameof(ITenantEntity.TenantId)),
                Expression.Property(Expression.Constant(this), currentTenantId));

            modelBuilder.Entity(entityType.ClrType)
                .HasQueryFilter(TenantFilter, Expression.Lambda(body, entity));
        }
    }

    public override int SaveChanges(bool acceptAllChangesOnSuccess)
    {
        ApplyTenantRules();
        return base.SaveChanges(acceptAllChangesOnSuccess);
    }

    public override Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        ApplyTenantRules();
        return base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
    }

    /// <summary>
    /// Save se pehle har tenant row ki jaanch:
    ///  - Nayi row me TenantId nahi diya -> current coaching ka laga do
    ///  - Doosri coaching ki row likhne ki koshish -> exception (System mode chhod kar)
    ///  - TenantId badalna (row ko doosri coaching me le jaana) -> kabhi allowed nahi
    /// </summary>
    private void ApplyTenantRules()
    {
        foreach (var entry in ChangeTracker.Entries<ITenantEntity>())
        {
            if (entry.State is not (EntityState.Added or EntityState.Modified or EntityState.Deleted)) continue;

            var entityName = entry.Metadata.ClrType.Name;

            if (entry.State == EntityState.Added && entry.Entity.TenantId == Guid.Empty && tenantContext.HasTenant)
                entry.Entity.TenantId = tenantContext.TenantId;

            if (entry.Entity.TenantId == Guid.Empty)
                throw new InvalidOperationException($"{entityName} has no TenantId.");

            if (entry.State == EntityState.Modified && entry.Property(e => e.TenantId).IsModified)
                throw new InvalidOperationException($"{entityName}.TenantId cannot be changed.");

            if (!tenantContext.IsSystem && entry.Entity.TenantId != CurrentTenantId)
                throw new InvalidOperationException(
                    $"Cross-tenant write blocked: {entityName} belongs to another coaching.");
        }
    }
}
