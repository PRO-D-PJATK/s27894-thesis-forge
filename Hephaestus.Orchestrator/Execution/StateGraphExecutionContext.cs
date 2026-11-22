using Microsoft.Extensions.Logging;

namespace Hephaestus.Orchestrator.Execution;

public class StateGraphExecutionContext
{
    public required ILogger Logger { get; init; }
    public required int MaxParallelism { get; init; }
    public required TimeSpan DefaultUnitTimeout { get; init; }
}
