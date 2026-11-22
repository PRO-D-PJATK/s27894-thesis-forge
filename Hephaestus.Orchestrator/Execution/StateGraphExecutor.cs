using Hephaestus.Core;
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
            foreach (var unit in Graph.Units)
            {
                await ExecuteUnitAsync(unit, ct);
            }

            await FinishRunAsync(run, RunStatus.Succeeded, null);
        }
        catch (Exception ex)
        {
            var error = ex switch
            {
                OperationCanceledException => "Cancelled",
                UnitFailedException => ex.Message,
                _ => ex.ToString()
            };
            await FinishRunAsync(run, RunStatus.Failed, error);
            throw;
        }
    }

    private async Task ExecuteUnitAsync(BoundUnit unit, CancellationToken ct)
    {
        var spec = unit.ToContainerSpec();
        using var unitScope = Logger.BeginScope(new Dictionary<string, object?>
        {
            ["unit"] = unit.Name,
            ["image"] = spec.Image
        });

        var labels = new Dictionary<string, string>
        {
            ["hephaestus.run"] = context.RunId?.ToString() ?? "local",
            ["hephaestus.unit"] = unit.Name
        };

        await using var container = await runtime.CreateAsync(spec, labels, ct);
        using var containerScope = Logger.BeginScope(new Dictionary<string, object?> { ["container_id"] = container.Id });

        var exit = await container.RunAsync(line => LogOutput(line, spec.ClassifyLine), ct);
        if (!exit.Succeeded)
        {
            throw new UnitFailedException(unit.Name, exit);
        }

        Logger.LogInformation("Unit {Unit} succeeded", unit.Name);
    }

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
