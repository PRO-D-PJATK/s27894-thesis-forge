using Hephaestus.Core;
using Hephaestus.Core.Execution;
using Hephaestus.Orchestrator.Containers;
using Hephaestus.Orchestrator.Persistence;
using Microsoft.Extensions.Logging;

namespace Hephaestus.Orchestrator.Execution;

public class StateGraphExecutor(string path, StateGraphExecutionContext context, DockerRuntime runtime)
{
    private static readonly IReadOnlyDictionary<OutputStream, Dictionary<string, object?>> StreamScopes =
        Enum.GetValues<OutputStream>().ToDictionary(s => s,
            s => new Dictionary<string, object?> { ["stream"] = s.ToString().ToLowerInvariant() });

    public StateGraph Graph { get; } = StateGraphLoader.Load(path);
    public AppDbContext? Db { get; set; }

    private ILogger Logger => context.Logger;

    public async Task ExecuteAsync(CancellationToken ct)
    {
        var run = await StartRunAsync();
        context.RunId = run?.Id;

        using var scope = run is null
            ? null
            : Logger.BeginScope(new Dictionary<string, object?> { ["run_id"] = run.Id });

        try
        {
            Logger.LogInformation("Executing {Graph}", Graph.Name);
            var outcomes = await ExecuteUnitsAsync(ct);
            ct.ThrowIfCancellationRequested();

            if (outcomes.Values.Any(o => o != UnitOutcome.Succeeded))
            {
                throw new RunFailedException(outcomes);
            }

            await FinishRunAsync(run, RunStatus.Succeeded, null);
        }
        catch (Exception ex)
        {
            var error = ex switch
            {
                OperationCanceledException => "Cancelled",
                RunFailedException => ex.Message,
                _ => ex.ToString()
            };
            await FinishRunAsync(run, RunStatus.Failed, error);
            throw;
        }
    }

    private async Task<IReadOnlyDictionary<string, UnitOutcome>> ExecuteUnitsAsync(CancellationToken ct)
    {
        await using var workspace = await runtime.CreateWorkspaceAsync(RunLabels(), ct);
        var outcomes = await new DagScheduler(context.MaxParallelism)
            .RunAsync(Graph.Units, (unit, token) => ExecuteUnitAsync(unit, workspace, token), ct);

        foreach (var (unit, outcome) in outcomes)
        {
            Logger.Log(outcome == UnitOutcome.Succeeded ? LogLevel.Information : LogLevel.Warning,
                "Unit {Unit}: {Outcome}", unit, outcome);
        }

        return outcomes;
    }

    private async Task<bool> ExecuteUnitAsync(BoundUnit unit, RunWorkspace workspace, CancellationToken ct)
    {
        var spec = unit.ToContainerSpec();
        using var unitScope = Logger.BeginScope(new Dictionary<string, object?>
        {
            ["unit"] = unit.Name,
            ["image"] = spec.Image
        });

        try
        {
            var labels = RunLabels();
            labels["hephaestus.unit"] = unit.Name;

            await using var container = await runtime.CreateAsync(spec, workspace, labels, ct);
            using var containerScope =
                Logger.BeginScope(new Dictionary<string, object?> { ["container_id"] = container.Id });

            var exit = await container.RunAsync(line => LogOutput(line, spec.ClassifyLine), ct);
            if (exit.TimedOut)
            {
                Logger.LogError("Unit {Unit} timed out after {Timeout}", unit.Name, spec.Timeout);
            }
            else if (!exit.Succeeded)
            {
                Logger.LogError("Unit {Unit} failed with exit code {ExitCode}", unit.Name, exit.ExitCode);
            }

            return exit.Succeeded;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.LogError(ex, "Unit {Unit} could not be run", unit.Name);
            return false;
        }
    }

    private Dictionary<string, string> RunLabels() => new()
    {
        ["hephaestus.run"] = context.RunId?.ToString() ?? "local"
    };

    private void LogOutput(OutputLine line, LineClassifier? classify)
    {
        using var _ = Logger.BeginScope(StreamScopes[line.Stream]);
        Logger.Log(classify?.Invoke(line.Text) ?? LogLevel.Information, "{Line}", line.Text);
    }

    private async Task<Run?> StartRunAsync()
    {
        if (Db is null)
        {
            return null;
        }

        var run = new Run { GraphName = Graph.Name };
        Db.Runs.Add(run);
        await Db.SaveChangesAsync();
        return run;
    }

    private async Task FinishRunAsync(Run? run, RunStatus status, string? error)
    {
        if (Db is null || run is null)
        {
            return;
        }

        run.Status = status;
        run.Error = error;
        run.FinishedAt = DateTimeOffset.UtcNow;
        await Db.SaveChangesAsync(CancellationToken.None);
    }
}
