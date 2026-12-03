using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Forge.Data;

public class FailureCluster
{
    public long Id { get; set; }
    public required string Title { get; set; }
    public int OccurrenceCount { get; set; }
    public DateTimeOffset FirstSeenAt { get; set; }
    public DateTimeOffset LastSeenAt { get; set; }
    public List<FailureOccurrence> Occurrences { get; set; } = [];
}

internal sealed class FailureClusterConfiguration : IEntityTypeConfiguration<FailureCluster>
{
    public void Configure(EntityTypeBuilder<FailureCluster> e)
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
    }
}
