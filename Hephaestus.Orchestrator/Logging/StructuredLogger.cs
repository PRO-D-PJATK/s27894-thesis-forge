using Microsoft.Extensions.Logging;

namespace Hephaestus.Orchestrator.Logging;

internal class StructuredLogger(string category, StructuredLoggerProvider provider) : ILogger
{
    public IDisposable? BeginScope<TState>(TState state) where TState : notnull
        => provider.ScopeProvider.Push(state);
    
    public bool IsEnabled(LogLevel logLevel)
        => logLevel != LogLevel.None && logLevel >= provider.MinimumLevel;

    public void Log<TState>(LogLevel level, EventId eventId, TState state,
        Exception? exception, Func<TState, Exception?, string> formatter)
    {
        if (!IsEnabled(level))
        {
            return;
        }
        
        var props = new Dictionary<string, object?>();
        string? template = null;

        if (state is IEnumerable<KeyValuePair<string, object?>> kvs)
        {
            foreach (var (key, value) in kvs)
            {
                if (key == "{OriginalFormat}")
                {
                    template = value as string;
                }
                else
                {
                    props[key] = Normalize(value);
                }
            }
        }
        
        provider.ScopeProvider.ForEachScope(static (scope, p) =>
        {
            if (scope is IEnumerable<KeyValuePair<string, object?>> scopeKvs)
            {
                foreach (var (key, value) in scopeKvs)
                {
                    if (key != "{OriginalFormat}")
                    {
                        p.TryAdd(key, Normalize(value));
                    }
                }
            }
        }, props);
        
        provider.Enqueue(new LogEvent(DateTimeOffset.UtcNow, level, category, eventId,
            template, formatter(state, exception), props, exception));
    }
    
    private static object? Normalize(object? v) => v switch
    {
        null or string or bool or int or long or double or decimal
            or Guid or DateTime or DateTimeOffset or TimeSpan => v,
        _ => v.ToString()
    };
}