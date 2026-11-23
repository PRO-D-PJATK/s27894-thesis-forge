namespace Hephaestus.Orchestrator.Persistence;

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
