using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;
using Tasks.Adapter.Infrastructure.Persistence;

namespace Tasks.Adapter.Infrastructure;

public sealed class DesignTimeDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
    {
        var options = new DbContextOptionsBuilder<AppDbContext>()
            .UseNpgsql("fake_connection_string_for_design_time")
            .Options;

        return new AppDbContext(options);
    }
}