using Microsoft.Extensions.Logging;

namespace Hephaestus.Demo.Logging;

public sealed record LogEvent(DateTimeOffset Timestamp, LogLevel Level, string Category, EventId EventId,
    string? MessageTemplate, string Message, IReadOnlyDictionary<string, object?> Properties, Exception? Exception);