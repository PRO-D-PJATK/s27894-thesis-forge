using Hephaestus.Orchestrator.Logging.Targets;
using Hephaestus.Orchestrator.Logging.Targets.Clickhouse;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Hephaestus.Orchestrator.Logging;

public class StructuredLoggerBuilder
{
    private readonly List<(ILogTarget, TargetOptions)> _targets = [];
    private LogLevel _minimumLevel = LogLevel.Information;

    public StructuredLoggerBuilder SetMinimumLevel(LogLevel minimumLevel)
    {
        _minimumLevel = minimumLevel;
        return this;
    }
    
    public StructuredLoggerBuilder AddTarget(ILogTarget target, Action<TargetOptions>? configure = null)
    {
        var opt = new TargetOptions();
        configure?.Invoke(opt);
        _targets.Add((target, opt));
        return this;
    }
    
    internal StructuredLoggerProvider Build() 
        => new(_minimumLevel, _targets);

    public StructuredLoggerBuilder AddConsole()
        => AddTarget(new ConsoleTarget());
    
    public StructuredLoggerBuilder AddJsonFile(string path)
        => AddTarget(new JsonFileTarget(path), o =>
        {
            o.BatchSize = 500;
            o.FlushInterval = TimeSpan.FromSeconds(1);
        });

    public StructuredLoggerBuilder AddClickHouse(string connectionString, string table)
        => AddTarget(new ClickHouseTarget(connectionString, table), o =>
        {
            o.BatchSize = 5_000;
            o.FlushInterval = TimeSpan.FromSeconds(2);
            o.MinimumLevel = LogLevel.Information;
        });
}

public static class StructuredLoggingExtensions
{
    public static ILoggingBuilder AddStructured(this ILoggingBuilder logging, Action<StructuredLoggerBuilder> configure)
    {
        var builder = new StructuredLoggerBuilder();
        configure(builder);
        logging.Services.AddSingleton<ILoggerProvider>(_ => builder.Build());
        return logging;
    }
}