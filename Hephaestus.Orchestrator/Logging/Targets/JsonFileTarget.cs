using System.Text.Json;

namespace Hephaestus.Orchestrator.Logging.Targets;

public class JsonFileTarget : ILogTarget
{
    private readonly StreamWriter _writer;
    
    public JsonFileTarget(string path)
    {
        var fullPath = Path.GetFullPath(path);
        Directory.CreateDirectory(Path.GetDirectoryName(fullPath)!); 

        _writer = new StreamWriter(
            new FileStream(fullPath, FileMode.Append, FileAccess.Write, FileShare.Read));
    }

    public async ValueTask WriteAsync(IReadOnlyList<LogEvent> batch, CancellationToken ct)
    {
        foreach (var e in batch)
        {
            await _writer.WriteLineAsync(JsonSerializer.Serialize(new
            {
                ts = e.Timestamp, level = e.Level.ToString(), category = e.Category,
                eventId = e.EventId.Id, template = e.MessageTemplate, message = e.Message,
                props = e.Properties, exception = e.Exception?.ToString()
            }));
        }

        await _writer.FlushAsync(ct);
    }
    
    public ValueTask DisposeAsync() => _writer.DisposeAsync();
}