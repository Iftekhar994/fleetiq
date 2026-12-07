using Microsoft.EntityFrameworkCore;
using FleetIQ.Infrastructure.Identity;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;

namespace FleetIQ.Infrastructure.Persistence;

public class FleetIQDbContext : IdentityDbContext<ApplicationUser, IdentityRole<Guid>, Guid>
{
    public FleetIQDbContext(DbContextOptions<FleetIQDbContext> options)
        : base(options)
    {
    }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.Entity<ApplicationUser>(user =>
        {
            user.Property(x => x.FullName).IsRequired().HasMaxLength(150);
            user.Property(x => x.Email).IsRequired().HasMaxLength(256);
            user.Property(x => x.NormalizedEmail).IsRequired().HasMaxLength(256);
            user.HasIndex(x => x.NormalizedEmail).HasDatabaseName("EmailIndex").IsUnique();
            user.Property(x => x.CreatedAt).HasColumnType("timestamp with time zone");
            user.Property(x => x.DeactivatedAt).HasColumnType("timestamp with time zone");
        });
    }
}
