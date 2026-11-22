namespace Hephaestus.Core.Execution;

public enum UnitOutcome
{
    Succeeded,
    Failed,
    Skipped,
    Cancelled
}

public delegate Task<bool> UnitExecutor(BoundUnit unit, CancellationToken ct);

public sealed class DagScheduler(int maxParallelism)
{
    public async Task<IReadOnlyDictionary<string, UnitOutcome>> RunAsync(
        IReadOnlyList<BoundUnit> units, UnitExecutor execute, CancellationToken ct)
    {
        using var slots = new SemaphoreSlim(maxParallelism);
        var outcomes = new Dictionary<string, Task<UnitOutcome>>();

        foreach (var unit in Topology.Sort(units))
        {
            var dependencies = unit.Options.DependsOn.Select(d => outcomes[d]).ToList();
            outcomes[unit.Name] = RunWhenReadyAsync(unit, dependencies, slots, execute, ct);
        }

        await Task.WhenAll(outcomes.Values);
        return outcomes.ToDictionary(kv => kv.Key, kv => kv.Value.Result);
    }

    private static async Task<UnitOutcome> RunWhenReadyAsync(BoundUnit unit, List<Task<UnitOutcome>> dependencies,
        SemaphoreSlim slots, UnitExecutor execute, CancellationToken ct)
    {
        var dependencyOutcomes = await Task.WhenAll(dependencies);
        if (dependencyOutcomes.Any(o => o != UnitOutcome.Succeeded))
        {
            return UnitOutcome.Skipped;
        }

        try
        {
            await slots.WaitAsync(ct);
        }
        catch (OperationCanceledException)
        {
            return UnitOutcome.Cancelled;
        }

        try
        {
            return await execute(unit, ct) ? UnitOutcome.Succeeded : UnitOutcome.Failed;
        }
        catch (OperationCanceledException) when (ct.IsCancellationRequested)
        {
            return UnitOutcome.Cancelled;
        }
        finally
        {
            slots.Release();
        }
    }
}
