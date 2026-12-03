using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Forge.Data;

public enum UnitRunStatus
{
    Pending,
    Running,
    Succeeded,
    Failed,
    Skipped,
    Cancelled
}

public class UnitRun
{
    public long Id { get; set; }
    public long RunId { get; set; }
    public required string UnitName { get; set; }
    public required string Image { get; set; }
    public UnitRunStatus Status { get; set; } = UnitRunStatus.Pending;
    public long? ExitCode { get; set; }
    public string? ContainerId { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public string? Error { get; set; }
}

internal sealed class UnitRunConfiguration : IEntityTypeConfiguration<UnitRun>
{
    public void Configure(EntityTypeBuilder<UnitRun> e)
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
    }
}
