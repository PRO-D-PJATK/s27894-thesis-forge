namespace Hephaestus.Orchestrator.Logging;

public interface ILogTarget : IAsyncDisposable
{
    ValueTask WriteAsync(IReadOnlyList<LogEvent> batch, CancellationToken ct);
}