namespace Hephaestus.Orchestrator.Persistence;

public class FailureCluster
{
    public long Id { get; set; }
    public required string Title { get; set; }
    public int OccurrenceCount { get; set; }
    public DateTimeOffset FirstSeenAt { get; set; }
    public DateTimeOffset LastSeenAt { get; set; }
    public List<FailureOccurrence> Occurrences { get; set; } = [];
}
