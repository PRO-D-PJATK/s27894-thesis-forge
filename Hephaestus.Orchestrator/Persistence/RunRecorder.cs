using Hephaestus.Core;
using Hephaestus.Core.Execution;
using Microsoft.EntityFrameworkCore;

namespace Hephaestus.Orchestrator.Persistence;

public sealed class RunRecorder : IDisposable
{
    private const string AbandonedError = "Abandoned: the orchestrator stopped before the run finished.";

    private readonly AppDbContext _db;
    private readonly Run _run;
    private readonly IReadOnlyDictionary<string, UnitRun> _units;
    private readonly SemaphoreSlim _dbAccess = new(1);

    private RunRecorder(AppDbContext db, Run run)
    {
        _db = db;
        _run = run;
        _units = run.Units.ToDictionary(u => u.UnitName);
    }

    public long RunId => _run.Id;

    public static async Task<RunRecorder> StartAsync(AppDbContext db, StateGraph graph, string graphFile)
    {
        var run = new Run
        {
            GraphName = graph.Name,
            GraphFile = graphFile,
            Units = graph.Units.Select(u => new UnitRun { UnitName = u.Name, Image = u.Image }).ToList()
        };
        db.Runs.Add(run);
        await db.SaveChangesAsync();
        return new RunRecorder(db, run);
    }

    public static async Task<int> MarkAbandonedAsync(AppDbContext db)
    {
        var now = DateTimeOffset.UtcNow;
        await db.UnitRuns
            .Where(u => u.Status == UnitRunStatus.Pending || u.Status == UnitRunStatus.Running)
            .ExecuteUpdateAsync(s => s
                .SetProperty(u => u.Status, UnitRunStatus.Cancelled)
                .SetProperty(u => u.FinishedAt, now)
                .SetProperty(u => u.Error, AbandonedError));

        return await db.Runs
            .Where(r => r.Status == RunStatus.Running)
            .ExecuteUpdateAsync(s => s
                .SetProperty(r => r.Status, RunStatus.Failed)
                .SetProperty(r => r.FinishedAt, now)
                .SetProperty(r => r.Error, AbandonedError));
    }

    public Task UnitStartedAsync(string unit) => SaveAsync(() =>
    {
        _units[unit].Status = UnitRunStatus.Running;
        _units[unit].StartedAt = DateTimeOffset.UtcNow;
    });

    public Task UnitFinishedAsync(string unit, bool succeeded, long? exitCode, string? containerId, string? error) =>
        SaveAsync(() =>
        {
            var record = _units[unit];
            record.Status = succeeded ? UnitRunStatus.Succeeded : UnitRunStatus.Failed;
            record.ExitCode = exitCode;
            record.ContainerId = containerId;
            record.Error = error;
            record.FinishedAt = DateTimeOffset.UtcNow;
        });

    public Task FinishAsync(RunStatus status, string? error, IReadOnlyDictionary<string, UnitOutcome>? outcomes) =>
        SaveAsync(() =>
        {
            var now = DateTimeOffset.UtcNow;
            foreach (var record in _units.Values.Where(u => u.Status is UnitRunStatus.Pending or UnitRunStatus.Running))
            {
                record.Status = outcomes?.GetValueOrDefault(record.UnitName) switch
                {
                    UnitOutcome.Cancelled => UnitRunStatus.Cancelled,
                    UnitOutcome.Failed => UnitRunStatus.Failed,
                    _ => UnitRunStatus.Skipped
                };
                record.FinishedAt = now;
            }

            _run.Status = status;
            _run.Error = error;
            _run.FinishedAt = now;
        });

    private async Task SaveAsync(Action mutate)
    {
        await _dbAccess.WaitAsync();
        try
        {
            mutate();
            await _db.SaveChangesAsync(CancellationToken.None);
        }
        finally
        {
            _dbAccess.Release();
        }
    }

    public void Dispose() => _dbAccess.Dispose();
}
