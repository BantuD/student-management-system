using Coaching.Domain.Platform;
using Coaching.Domain.Users;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Coaching.Infrastructure.Persistence.Configurations;

public sealed class UserConfiguration : IEntityTypeConfiguration<User>
{
    public void Configure(EntityTypeBuilder<User> builder)
    {
        builder.ToTable("users");
        builder.HasKey(u => u.Id);

        builder.HasOne<Tenant>().WithMany()
            .HasForeignKey(u => u.TenantId)
            .OnDelete(DeleteBehavior.Restrict); // coaching delete karne se uske users chupchaap delete na hon

        builder.Property(u => u.FullName).HasMaxLength(150).IsRequired();
        builder.Property(u => u.Phone).HasMaxLength(10).IsRequired();
        builder.Property(u => u.Email).HasMaxLength(254);
        builder.Property(u => u.Role).HasConversion<string>().HasMaxLength(20);
        builder.Property(u => u.PasswordHash).HasMaxLength(200).IsRequired();

        // Phone sirf coaching ke ANDAR unique: ek hi number do coachings me ho sakta hai.
        // tenant_id pehle, taaki "is coaching ke users" wali har query isi index se chale.
        builder.HasIndex(u => new { u.TenantId, u.Phone }).IsUnique();

        builder.HasIndex(u => new { u.TenantId, u.Email })
            .IsUnique()
            .HasFilter("email IS NOT NULL");
    }
}
