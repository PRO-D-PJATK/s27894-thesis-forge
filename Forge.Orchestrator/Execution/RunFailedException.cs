using Forge.Core.Execution;

namespace Forge.Orchestrator.Execution;

public sealed class RunFailedException(IReadOnlyDictionary<string, UnitOutcome> outcomes) : Exception(
    "Run failed: " + string.Join(", ", outcomes
        .Where(o => o.Value != UnitOutcome.Succeeded)
        .Select(o => $"{o.Key} ({o.Value})")));
