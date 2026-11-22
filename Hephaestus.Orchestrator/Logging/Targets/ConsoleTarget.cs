namespace Hephaestus.Orchestrator.Logging.Targets;

public class ConsoleTarget : ILogTarget
{
    public ValueTask DisposeAsync() => ValueTask.CompletedTask;

    public ValueTask WriteAsync(IReadOnlyList<LogEvent> batch, CancellationToken ct)
    {
        foreach (var e in batch)
        {
            Console.Out.WriteLine($"{e.Timestamp:HH:mm:ss.fff} [{e.Level,-11}] {e.Category}: {e.Message}");
            if (e.Exception is not null)
            {
                Console.Out.WriteLine(e.Exception);
            }
        }
        return ValueTask.CompletedTask;
    }
}