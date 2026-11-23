using Hephaestus.Orchestrator.Failures;

namespace Hephaestus.Orchestrator.Persistence;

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

    public static FailureOccurrence From(FailureReport report, UnitRun unit, string graphName)
    {
        var normalized = FailureText.Normalize(report);
        return new FailureOccurrence
        {
            UnitRunId = unit.Id,
            RunId = unit.RunId,
            GraphName = graphName,
            UnitName = unit.UnitName,
            Kind = report.Kind,
            Summary = report.Summary,
            SignalText = string.Join('\n', report.SignalLines),
            TailText = string.Join('\n', report.Tail),
            NormalizedText = normalized,
            Fingerprint = FailureText.Fingerprint(normalized)
        };
    }
}
