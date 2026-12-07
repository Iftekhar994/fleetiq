using Microsoft.EntityFrameworkCore;

namespace FleetIQ.Infrastructure.Persistence;

public class FleetIQDbContext : DbContext
{
    public FleetIQDbContext(DbContextOptions<FleetIQDbContext> options)
        : base(options)
    {
    }
}
