using System.Collections.Concurrent;
using Hephaestus.Core.Execution;
using Hephaestus.Core.UnitSpecs;

namespace Hephaestus.Core.Tests;

public class DagSchedulerTests
{
    private static readonly TimeSpan TestTimeout = TimeSpan.FromSeconds(5);

    private static BoundUnit Unit(string name, params string[] dependsOn) => new(
        new PrintSpec { Name = name, Message = name },
        new UnitOptions(null, null, new Dictionary<string, string>(), dependsOn, []),
        "busybox");

    [Fact]
    public async Task Runs_independent_units_concurrently()
    {
        var bothStarted = new TaskCompletionSource();
        var started = 0;

        var outcomes = await new DagScheduler(4).RunAsync([Unit("a"), Unit("b")], async (_, _) =>
        {
            if (Interlocked.Increment(ref started) == 2)
            {
                bothStarted.SetResult();
            }

            await bothStarted.Task.WaitAsync(TestTimeout);
            return true;
        }, CancellationToken.None);

        Assert.All(outcomes.Values, o => Assert.Equal(UnitOutcome.Succeeded, o));
    }

    [Fact]
    public async Task Never_exceeds_max_parallelism()
    {
        var running = 0;
        var peak = 0;
        var units = Enumerable.Range(0, 6).Select(i => Unit($"u{i}")).ToList();

        await new DagScheduler(2).RunAsync(units, async (_, _) =>
        {
            var now = Interlocked.Increment(ref running);
            InterlockedMax(ref peak, now);
            await Task.Delay(30);
            Interlocked.Decrement(ref running);
            return true;
        }, CancellationToken.None);

        Assert.Equal(2, peak);
    }

    [Fact]
    public async Task Starts_units_only_after_dependencies_finish()
    {
        var finished = new ConcurrentBag<string>();
        var violations = new ConcurrentBag<string>();
        BoundUnit[] units = [Unit("build", "clone"), Unit("clone"), Unit("test", "build", "clone")];

        await new DagScheduler(4).RunAsync(units, async (unit, _) =>
        {
            foreach (var dependency in unit.Options.DependsOn.Where(d => !finished.Contains(d)))
            {
                violations.Add($"{unit.Name} started before {dependency} finished");
            }

            await Task.Delay(10);
            finished.Add(unit.Name);
            return true;
        }, CancellationToken.None);

        Assert.Empty(violations);
        Assert.Equal(3, finished.Count);
    }

    [Fact]
    public async Task Skips_transitive_dependents_of_a_failed_unit_but_runs_other_branches()
    {
        BoundUnit[] units =
        [
            Unit("clone"),
            Unit("backend", "clone"),
            Unit("backend-tests", "backend"),
            Unit("deploy", "backend-tests", "frontend"),
            Unit("frontend", "clone")
        ];

        var outcomes = await new DagScheduler(4).RunAsync(units,
            (unit, _) => Task.FromResult(unit.Name != "backend"), CancellationToken.None);

        Assert.Equal(UnitOutcome.Succeeded, outcomes["clone"]);
        Assert.Equal(UnitOutcome.Failed, outcomes["backend"]);
        Assert.Equal(UnitOutcome.Skipped, outcomes["backend-tests"]);
        Assert.Equal(UnitOutcome.Skipped, outcomes["deploy"]);
        Assert.Equal(UnitOutcome.Succeeded, outcomes["frontend"]);
    }

    [Fact]
    public async Task Cancellation_marks_running_unit_cancelled_and_skips_dependents()
    {
        using var cts = new CancellationTokenSource();
        var outcomes = await new DagScheduler(4).RunAsync([Unit("slow"), Unit("after", "slow")], async (_, ct) =>
        {
            await cts.CancelAsync();
            await Task.Delay(TestTimeout, ct);
            return true;
        }, cts.Token);

        Assert.Equal(UnitOutcome.Cancelled, outcomes["slow"]);
        Assert.Equal(UnitOutcome.Skipped, outcomes["after"]);
    }

    private static void InterlockedMax(ref int target, int value)
    {
        int current;
        while (value > (current = Volatile.Read(ref target)) &&
               Interlocked.CompareExchange(ref target, value, current) != current)
        {
        }
    }
}
