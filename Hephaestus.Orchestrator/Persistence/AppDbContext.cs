using Hephaestus.Orchestrator.Configuration;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace Hephaestus.Orchestrator.Persistence;

public class AppDbContext(DbContextOptions<AppDbContext> options) : DbContext(options)
{
    public DbSet<Run> Runs => Set<Run>();
    public DbSet<UnitRun> UnitRuns => Set<UnitRun>();
    public DbSet<FailureCluster> FailureClusters => Set<FailureCluster>();
    public DbSet<FailureOccurrence> FailureOccurrences => Set<FailureOccurrence>();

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

        modelBuilder.Entity<FailureCluster>(e =>
        {
            e.ToTable("failure_clusters");
            e.HasKey(c => c.Id);
            e.Property(c => c.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(c => c.Title).HasColumnName("title").IsRequired();
            e.Property(c => c.OccurrenceCount).HasColumnName("occurrence_count");
            e.Property(c => c.FirstSeenAt).HasColumnName("first_seen_at");
            e.Property(c => c.LastSeenAt).HasColumnName("last_seen_at");
            e.HasIndex(c => c.LastSeenAt);
            e.HasMany(c => c.Occurrences).WithOne(o => o.Cluster).HasForeignKey(o => o.ClusterId)
                .OnDelete(DeleteBehavior.SetNull);
        });

        modelBuilder.Entity<FailureOccurrence>(e =>
        {
            e.ToTable("failure_occurrences");
            e.HasKey(o => o.Id);
            e.Property(o => o.Id).HasColumnName("id").UseIdentityAlwaysColumn();
            e.Property(o => o.UnitRunId).HasColumnName("unit_run_id");
            e.Property(o => o.RunId).HasColumnName("run_id");
            e.Property(o => o.GraphName).HasColumnName("graph_name").IsRequired();
            e.Property(o => o.UnitName).HasColumnName("unit_name").IsRequired();
            e.Property(o => o.Kind).HasColumnName("kind").HasConversion<string>().HasMaxLength(32);
            e.Property(o => o.Summary).HasColumnName("summary").IsRequired();
            e.Property(o => o.SignalText).HasColumnName("signal_text").IsRequired();
            e.Property(o => o.TailText).HasColumnName("tail_text").IsRequired();
            e.Property(o => o.NormalizedText).HasColumnName("normalized_text").IsRequired();
            e.Property(o => o.Fingerprint).HasColumnName("fingerprint").HasMaxLength(64).IsRequired();
            e.Property(o => o.ClusterId).HasColumnName("cluster_id");
            e.Property(o => o.Similarity).HasColumnName("similarity");
            e.Property(o => o.Status).HasColumnName("status").HasConversion<string>().HasMaxLength(32);
            e.Property(o => o.CreatedAt).HasColumnName("created_at");
            e.HasOne<UnitRun>().WithMany().HasForeignKey(o => o.UnitRunId).OnDelete(DeleteBehavior.Cascade);
            e.HasIndex(o => o.UnitRunId).IsUnique();
            e.HasIndex(o => o.RunId);
            e.HasIndex(o => o.Fingerprint);
            e.HasIndex(o => o.Status);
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
