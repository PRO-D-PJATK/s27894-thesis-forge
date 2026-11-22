namespace Hephaestus.Orchestrator.Persistence;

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
