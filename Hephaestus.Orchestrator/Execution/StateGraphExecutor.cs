using Hephaestus.Core;
using Hephaestus.Core.Execution;
using Hephaestus.Orchestrator.Containers;
using Hephaestus.Orchestrator.Failures;
using Hephaestus.Orchestrator.Persistence;
using Microsoft.Extensions.Logging;

namespace Hephaestus.Orchestrator.Execution;

public class StateGraphExecutor(string path, StateGraphExecutionContext context, DockerRuntime runtime)
{
    private static readonly IReadOnlyDictionary<OutputStream, Dictionary<string, object?>> StreamScopes =
        Enum.GetValues<OutputStream>().ToDictionary(s => s,
            s => new Dictionary<string, object?> { ["stream"] = s.ToString().ToLowerInvariant() });

    public StateGraph Graph { get; } = StateGraphLoader.Load(path);

    private ILogger Logger => context.Logger;

    public async Task ExecuteAsync(RunRecorder recorder, CancellationToken ct)
    {
        using var scope = Logger.BeginScope(new Dictionary<string, object?> { ["run_id"] = recorder.RunId });

        IReadOnlyDictionary<string, UnitOutcome>? outcomes = null;
        try
        {
            Logger.LogInformation("Executing {Graph}", Graph.Name);
            outcomes = await ExecuteUnitsAsync(recorder, ct);
            ct.ThrowIfCancellationRequested();

            if (outcomes.Values.Any(o => o != UnitOutcome.Succeeded))
            {
                throw new RunFailedException(outcomes);
            }

            await recorder.FinishAsync(RunStatus.Succeeded, null, outcomes);
        }
        catch (Exception ex)
        {
            var error = ex switch
            {
                OperationCanceledException => "Cancelled",
                RunFailedException => ex.Message,
                _ => ex.ToString()
            };
            await recorder.FinishAsync(RunStatus.Failed, error, outcomes);
            throw;
        }
    }

    private async Task<IReadOnlyDictionary<string, UnitOutcome>> ExecuteUnitsAsync(
        RunRecorder recorder, CancellationToken ct)
    {
        var labels = new Dictionary<string, string> { [DockerRuntime.RunLabel] = recorder.RunId.ToString() };
        await using var workspace = await runtime.CreateWorkspaceAsync(labels, ct);

        var outcomes = await new DagScheduler(context.MaxParallelism).RunAsync(Graph.Units,
            (unit, token) => ExecuteUnitAsync(unit, workspace, recorder, token), ct);

        foreach (var (unit, outcome) in outcomes)
        {
            Logger.Log(outcome == UnitOutcome.Succeeded ? LogLevel.Information : LogLevel.Warning,
                "Unit {Unit}: {Outcome}", unit, outcome);
        }

        return outcomes;
    }

    private async Task<bool> ExecuteUnitAsync(
        BoundUnit unit, RunWorkspace workspace, RunRecorder recorder, CancellationToken ct)
    {
        var spec = unit.ToContainerSpec();
        spec = spec with { Timeout = spec.Timeout ?? context.DefaultUnitTimeout };

        using var unitScope = Logger.BeginScope(new Dictionary<string, object?>
        {
            ["unit"] = unit.Name,
            ["image"] = spec.Image
        });

        await recorder.UnitStartedAsync(unit.Name);
        var capture = new FailureCapture(context.FailureTailLines, context.FailureMaxSignalLines,
            spec.ClassifyLine is not null);
        string? containerId = null;
        try
        {
            var labels = new Dictionary<string, string>
            {
                [DockerRuntime.RunLabel] = recorder.RunId.ToString(),
                [DockerRuntime.UnitLabel] = unit.Name
            };

            await using var container = await runtime.CreateAsync(spec, workspace, labels, ct);
            containerId = container.Id;
            using var containerScope =
                Logger.BeginScope(new Dictionary<string, object?> { ["container_id"] = container.Id });

            var exit = await container.RunAsync(line => LogOutput(line, spec.ClassifyLine, capture), ct);
            var (error, kind) = exit switch
            {
                { TimedOut: true } => ($"Timed out after {spec.Timeout}", FailureKind.Timeout),
                { Succeeded: false } => ($"Exited with code {exit.ExitCode}", FailureKind.ExitCode),
                _ => ((string?)null, default(FailureKind))
            };

            if (error is not null)
            {
                Logger.LogError("Unit {Unit} failed: {Error}", unit.Name, error);
            }

            await recorder.UnitFinishedAsync(unit.Name, exit.Succeeded,
                exit.TimedOut ? null : exit.ExitCode, containerId, error,
                error is null ? null : capture.ToReport(kind, error));
            return exit.Succeeded;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            Logger.LogError(ex, "Unit {Unit} could not be run", unit.Name);
            await recorder.UnitFinishedAsync(unit.Name, false, null, containerId, ex.Message,
                capture.ToReport(FailureKind.Exception, "Could not be run", ex));
            return false;
        }
    }

    private void LogOutput(OutputLine line, LineClassifier? classify, FailureCapture capture)
    {
        var level = classify?.Invoke(line.Text) ?? LogLevel.Information;
        capture.Add(line, level);
        using var _ = Logger.BeginScope(StreamScopes[line.Stream]);
        Logger.Log(level, "{Line}", line.Text);
    }
}
