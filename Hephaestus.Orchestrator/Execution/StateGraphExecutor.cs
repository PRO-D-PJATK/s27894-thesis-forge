using Hephaestus.Core;
using Hephaestus.Core.Execution;
using Hephaestus.Orchestrator.Persistence;
using Microsoft.Extensions.Logging;

namespace Hephaestus.Orchestrator.Execution;

public class StateGraphExecutor(string path)
{
    public StateGraphExecutionContext ExecutionContext { get; set; } = new();
    public StateGraph Graph { get; set; } = StateGraphLoader.Load(path);
    public AppDbContext? Db { get; set; }

    public async Task ExecuteAsync()
    {
        var run = await StartRunAsync();
        ExecutionContext.RunId = run?.Id;
        using var scope = run is null
            ? null
            : ExecutionContext.Logger?.BeginScope(new Dictionary<string, object?> { ["run_id"] = run.Id });

        try
        {
            await Console.Out.WriteLineAsync($"Executing {Graph.Name}");
            foreach (var unit in Graph.Units)
            {
                await unit.CreateAsync(ExecutionContext);
            }

            await FinishRunAsync(run, RunStatus.Succeeded, null);
        }
        catch (Exception ex)
        {
            await FinishRunAsync(run, RunStatus.Failed, ex.ToString());
            throw;
        }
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
        await Db.SaveChangesAsync();
    }
}

public class StateGraphExecutorBuilder
{
    public StateGraphExecutorBuilder(string path)
    {
        Executor = new(path);
    }

    public StateGraphExecutor Executor { get; set; }

    public StateGraphExecutorBuilder WithContext(StateGraphExecutionContext ctx)
    {
        Executor.ExecutionContext = ctx;
        return this;
    }

    public StateGraphExecutorBuilder WithDb(AppDbContext db)
    {
        Executor.Db = db;
        return this;
    }

    public async Task ExecuteAsync()
        => await Executor.ExecuteAsync();
}
