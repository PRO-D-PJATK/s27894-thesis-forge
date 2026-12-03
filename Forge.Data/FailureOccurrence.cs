using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Forge.Data;

public enum FailureKind
{
    ExitCode,
    Timeout,
    Exception
}

public enum FailureIndexStatus
{
    Pending,
    Indexed,
    Failed
}

public class FailureOccurrence
{
    public long Id { get; set; }
    public long UnitRunId { get; set; }
    public long RunId { get; set; }
    public required string GraphName { get; set; }
    public required string UnitName { get; set; }
    public FailureKind Kind { get; set; }
    public required string Summary { get; set; }
    public required string SignalText { get; set; }
    public required string TailText { get; set; }
    public required string NormalizedText { get; set; }
    public required string Fingerprint { get; set; }
    public long? ClusterId { get; set; }
    public FailureCluster? Cluster { get; set; }
    public double? Similarity { get; set; }
    public FailureIndexStatus Status { get; set; } = FailureIndexStatus.Pending;
    public DateTimeOffset CreatedAt { get; set; } = DateTimeOffset.UtcNow;
}

internal sealed class FailureOccurrenceConfiguration : IEntityTypeConfiguration<FailureOccurrence>
{
    public void Configure(EntityTypeBuilder<FailureOccurrence> e)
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
    }
}
