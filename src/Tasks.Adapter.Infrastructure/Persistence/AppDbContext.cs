using Microsoft.EntityFrameworkCore;
using Tasks.Domain;

namespace Tasks.Adapter.Infrastructure.Persistence;

public sealed class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options) 
{
    public DbSet<TaskItem> TaskItems { get; set; }

    protected override void OnModelCreating(ModelBuilder builder)
    {
        builder.Entity<TaskItem>()
            .Property(t => t.Version)
            .HasConversion(v => v.Value, v => new RowVersion(v))
            .IsRowVersion();
    }

    // ulong é somente regra de negócio para que o id do criador não venha como negativo
    protected override void ConfigureConventions(ModelConfigurationBuilder builder)
    {
        builder.Properties<ulong>().HaveConversion<long>();
    }
}