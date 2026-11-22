using System.Collections.Concurrent;
using Microsoft.Extensions.Logging;

namespace Hephaestus.Orchestrator.Logging;

[ProviderAlias("Structured")]
public class StructuredLoggerProvider : ILoggerProvider, ISupportExternalScope
{
    private readonly List<TargetPipeline> _pipelines;
    private readonly ConcurrentDictionary<string, StructuredLogger> _loggers = [];
    internal IExternalScopeProvider ScopeProvider { get; private set; } = new LoggerExternalScopeProvider();
    internal LogLevel MinimumLevel { get; set; } 
    
    internal StructuredLoggerProvider(LogLevel min, IEnumerable<(ILogTarget, TargetOptions)> targets)
    {
        MinimumLevel = min;
        _pipelines = targets.Select(t => new TargetPipeline(t.Item1, t.Item2)).ToList();
    }
    
    public ILogger CreateLogger(string category) 
        => _loggers.GetOrAdd(category, c => new StructuredLogger(c, this));
    
    public void SetScopeProvider(IExternalScopeProvider scopeProvider)
        => ScopeProvider = scopeProvider;
    
    internal void Enqueue(LogEvent e)
    {
        foreach (var p in _pipelines) p.Enqueue(e);
    }
    
    public void Dispose()
    {
        foreach (var p in _pipelines)
        {
            p.Complete();
        }
        Task.WhenAll(_pipelines.Select(p => p.Completion))
            .Wait(TimeSpan.FromSeconds(5)); // flush on shutdown
        foreach (var p in _pipelines)
        {
            p.DisposeTargetAsync()
                .AsTask()
                .Wait(TimeSpan.FromSeconds(2));
        }
    }
}