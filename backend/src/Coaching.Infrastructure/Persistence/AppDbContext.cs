using Coaching.Domain.Platform;
using Microsoft.EntityFrameworkCore;

namespace Coaching.Infrastructure.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    // Platform tables
    public DbSet<Tenant> Tenants => Set<Tenant>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        // Har table ki configuration alag IEntityTypeConfiguration class me hogi;
        // ye line is assembly ki saari configurations khud utha leti hai.
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);
    }
}
