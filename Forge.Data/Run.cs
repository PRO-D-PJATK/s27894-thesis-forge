using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Forge.Data;

public enum RunStatus
{
    Running,
    Succeeded,
    Failed
}

public class Run
{
    public long Id { get; set; }
    public required string GraphName { get; set; }
    public string? GraphFile { get; set; }
    public RunStatus Status { get; set; } = RunStatus.Running;
    public DateTimeOffset StartedAt { get; set; } = DateTimeOffset.UtcNow;
    public DateTimeOffset? FinishedAt { get; set; }
    public string? Error { get; set; }
    public List<UnitRun> Units { get; set; } = [];
}

internal sealed class RunConfiguration : IEntityTypeConfiguration<Run>
{
    public void Configure(EntityTypeBuilder<Run> e)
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
    }
}
