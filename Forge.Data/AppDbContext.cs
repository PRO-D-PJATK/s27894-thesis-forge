using Microsoft.EntityFrameworkCore;

namespace Forge.Data;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Run> Runs => Set<Run>();
    public DbSet<UnitRun> UnitRuns => Set<UnitRun>();
    public DbSet<FailureCluster> FailureClusters => Set<FailureCluster>();
    public DbSet<FailureOccurrence> FailureOccurrences => Set<FailureOccurrence>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
        => modelBuilder.ApplyConfigurationsFromAssembly(typeof(AppDbContext).Assembly);

    public static AppDbContext Create(string connectionString)
        => new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options);
}
