using Microsoft.Extensions.Logging;

namespace Forge.Orchestrator.Execution;

public class StateGraphExecutionContext
{
    public required ILogger Logger { get; init; }
    public required int MaxParallelism { get; init; }
    public required TimeSpan DefaultUnitTimeout { get; init; }
    public int FailureTailLines { get; init; } = 50;
    public int FailureMaxSignalLines { get; init; } = 20;
}
