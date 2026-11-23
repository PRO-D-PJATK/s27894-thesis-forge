using System.Collections.Concurrent;
using Hephaestus.Orchestrator.Containers;
using Hephaestus.Orchestrator.Execution;
using Hephaestus.Orchestrator.Failures;
using Hephaestus.Orchestrator.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Hephaestus.Orchestrator.Web;

public sealed class RunLauncher(
    GraphCatalog catalog,
    StateGraphExecutionContext context,
    DockerRuntime runtime,
    IDbContextFactory<AppDbContext> dbFactory,
    FailureIndexer failureIndexer) : IHostedService, IDisposable
{
    private readonly CancellationTokenSource _stopping = new();
    private readonly ConcurrentDictionary<long, Task> _active = new();

    private ILogger Logger => context.Logger;

    public event Action? RunsChanged;

    public int ActiveCount => _active.Count;

    public async Task<long> LaunchAsync(string graphFile)
    {
        var executor = new StateGraphExecutor(catalog.PathOf(graphFile), context, runtime);
        var db = await dbFactory.CreateDbContextAsync();
        RunRecorder recorder;
        try
        {
            recorder = await RunRecorder.StartAsync(db, executor.Graph, graphFile, failureIndexer.Enqueue);
        }
        catch
        {
            await db.DisposeAsync();
            throw;
        }

        // The run must be tracked before it can finish and untrack itself.
        var tracked = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        _active[recorder.RunId] = Task.Run(async () =>
        {
            await tracked.Task;
            await RunAsync(executor, db, recorder);
        });
        tracked.SetResult();

        RunsChanged?.Invoke();
        return recorder.RunId;
    }

    private async Task RunAsync(StateGraphExecutor executor, AppDbContext db, RunRecorder recorder)
    {
        var runId = recorder.RunId;
        using var scope = Logger.BeginScope(new Dictionary<string, object?> { ["run_id"] = runId });
        try
        {
            await executor.ExecuteAsync(recorder, _stopping.Token);
        }
        catch (RunFailedException e)
        {
            Logger.LogError("{Error}", e.Message);
        }
        catch (OperationCanceledException)
        {
            Logger.LogWarning("Run cancelled");
        }
        catch (Exception e)
        {
            Logger.LogError(e, "Run {RunId} crashed", runId);
        }
        finally
        {
            recorder.Dispose();
            await db.DisposeAsync();
            _active.TryRemove(runId, out _);
            RunsChanged?.Invoke();
        }
    }

    public Task StartAsync(CancellationToken ct) => Task.CompletedTask;

    public async Task StopAsync(CancellationToken ct)
    {
        await _stopping.CancelAsync();
        await Task.WhenAll(_active.Values).WaitAsync(ct);
    }

    public void Dispose() => _stopping.Dispose();
}
