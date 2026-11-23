using System.ComponentModel;
using Hephaestus.Orchestrator.Persistence;

namespace Hephaestus.Orchestrator.Chat;

public sealed class BuildTools
{
    [Description("Gets a run with its units, their status, exit codes and errors.")]
    public RunDto GetRun([Description("The run id, e.g. 42")] long runId)
        => new RunDto
        {
            Id = runId,
            GraphName = "Deploy Backend",
            GraphFile = "backend-deploy.stategraph",
            Status = RunStatus.Failed,
            StartedAt = DateTimeOffset.Now.AddMinutes(-15),
            FinishedAt = DateTimeOffset.Now.AddMinutes(-3).AddSeconds(-10),
            Error = "1>------- Finished building project: Finito.Web. Succeeded: False. Errors: 1. Warnings: 0\n",
            Units =
            [
                new UnitDto
                {
                    Id = 21,
                    ContainerId = "cba123af",
                    Error = "Compilation failed: MailNotifier does not implement INotifier.NotifyAsync",
                    ExitCode = 129,
                    StartedAt = DateTimeOffset.Now.AddMinutes(-12),
                    FinishedAt = DateTimeOffset.Now.AddMinutes(-5).AddSeconds(-13),
                    Name = "Compile .NET backend",
                    Status = UnitRunStatus.Failed
                }
            ]
        };
}

public class RunDto
{
    public long Id { get; set; }
    public string GraphName { get; set; }
    public string? GraphFile { get; set; }
    public RunStatus Status { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public string? Error { get; set; }
    public List<UnitDto> Units { get; set; } = [];
}

public class UnitDto
{
    public long Id { get; set; }
    public string Name { get; set; }
    public string Image { get; set; }
    public UnitRunStatus Status { get; set; }
    public long? ExitCode { get; set; }
    public string? ContainerId { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public string? Error { get; set; }
}