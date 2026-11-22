using Microsoft.Extensions.Logging;

namespace Hephaestus.Orchestrator.Logging;

public sealed class TargetOptions
{
    public LogLevel MinimumLevel { get; set; } = LogLevel.Trace;
    public int BatchSize { get; set; } = 1;
    public TimeSpan FlushInterval { get; set; } = TimeSpan.FromMilliseconds(200);
    public int QueueCapacity { get; set; } = 50_000;
}