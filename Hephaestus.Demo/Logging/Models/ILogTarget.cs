namespace Hephaestus.Demo.Logging;

public interface ILogTarget : IAsyncDisposable
{
    ValueTask WriteAsync(IReadOnlyList<LogEvent> batch, CancellationToken ct);
}