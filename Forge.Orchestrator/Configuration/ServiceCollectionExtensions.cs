using Forge.Orchestrator.Containers;
using Forge.Orchestrator.Execution;
using Forge.Orchestrator.Logging;
using Forge.Orchestrator.Web;
using MudBlazor.Services;

namespace Forge.Orchestrator.Configuration;

public static class ServiceCollectionExtensions
{
    // Pipeline output goes to its own logger factory (console, JSON file, ClickHouse), separate from the
    // app's ASP.NET logging, so it is registered under a key instead of replacing ILoggerFactory.
    private const string ExecutionLogsKey = "execution";

    public static IServiceCollection AddExecution(this IServiceCollection services, AppOptions options) =>
        services
            .AddSingleton(options)
            .AddKeyedSingleton(ExecutionLogsKey, (_, _) => CreateExecutionLogs(options.Logging))
            .AddSingleton(sp => DockerRuntime.Connect(options.Registry.Container, sp.GetExecutionLogger()))
            .AddSingleton(sp => new StateGraphExecutionContext
            {
                Logger = sp.GetExecutionLogger(),
                MaxParallelism = options.Execution.MaxParallelism,
                DefaultUnitTimeout = options.Execution.DefaultUnitTimeout,
                FailureTailLines = options.Failures.TailLines,
                FailureMaxSignalLines = options.Failures.MaxSignalLines
            })
            .AddSingleton<RunLauncher>()
            .AddHostedService(sp => sp.GetRequiredService<RunLauncher>());

    public static IServiceCollection AddWebUi(this IServiceCollection services)
    {
        services.AddMudServices();
        services.AddRazorComponents().AddInteractiveServerComponents();
        return services;
    }

    internal static ILogger GetExecutionLogger(this IServiceProvider services) =>
        services.GetRequiredKeyedService<ILoggerFactory>(ExecutionLogsKey).CreateLogger<StateGraphExecutor>();

    private static ILoggerFactory CreateExecutionLogs(LoggingConfig logging) =>
        LoggerFactory.Create(builder => builder
            .AddStructured(log => log
                .AddConsole()
                .AddJsonFile(Path.GetFullPath(logging.LogPath))
                .AddClickHouse(logging.Clickhouse.ConnectionString, logging.Clickhouse.Table)));
}
