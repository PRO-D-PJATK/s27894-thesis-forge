using Hephaestus.Orchestrator.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Hephaestus.Orchestrator.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Run> Runs => Set<Run>();
    public DbSet<UnitRun> UnitRuns => Set<UnitRun>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Run>(e =>
        {
            e.ToTable("runs");
            e.HasKey(r => r.Id);
            e.Property(r => r.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(r => r.GraphName).HasColumnName("graph_name").IsRequired();
            e.Property(r => r.GraphFile).HasColumnName("graph_file");
            e.HasIndex(r => new { r.GraphFile, r.StartedAt });
            e.Property(r => r.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
            e.Property(r => r.StartedAt).HasColumnName("started_at");
            e.Property(r => r.FinishedAt).HasColumnName("finished_at");
            e.Property(r => r.Error).HasColumnName("error");
            e.HasMany(r => r.Units).WithOne().HasForeignKey(u => u.RunId).OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<UnitRun>(e =>
        {
            e.ToTable("unit_runs");
            e.HasKey(u => u.Id);
            e.Property(u => u.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(u => u.RunId).HasColumnName("run_id");
            e.Property(u => u.UnitName).HasColumnName("unit_name").IsRequired();
            e.Property(u => u.Image).HasColumnName("image").IsRequired();
            e.Property(u => u.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
            e.Property(u => u.ExitCode).HasColumnName("exit_code");
            e.Property(u => u.ContainerId).HasColumnName("container_id").HasMaxLength(64);
            e.Property(u => u.StartedAt).HasColumnName("started_at");
            e.Property(u => u.FinishedAt).HasColumnName("finished_at");
            e.Property(u => u.Error).HasColumnName("error");
            e.HasIndex(u => new { u.RunId, u.UnitName }).IsUnique();
        });
    }

    public static AppDbContext Create(string connectionString)
        => new(new DbContextOptionsBuilder<AppDbContext>().UseNpgsql(connectionString).Options);
}

public class AppDbContextFactory : IDesignTimeDbContextFactory<AppDbContext>
{
    public AppDbContext CreateDbContext(string[] args)
        => AppDbContext.Create(AppConfiguration.Load().Postgres.ConnectionString);
}
