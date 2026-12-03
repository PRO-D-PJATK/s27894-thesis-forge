using Forge.Data;
using Forge.Orchestrator.Containers;
using Forge.Orchestrator.Execution;
using Forge.Orchestrator.Logging.Targets.Clickhouse;
using Microsoft.EntityFrameworkCore;

namespace Forge.Orchestrator.Configuration;

public static class ServiceProviderExtensions
{
    public static Task EnsureLogTableAsync(this IServiceProvider services)
    {
        var clickhouse = services.GetRequiredService<AppOptions>().Logging.Clickhouse;
        return ClickHouseTarget.EnsureTableAsync(clickhouse.ConnectionString, clickhouse.Table);
    }

    public static async Task RecoverFromCrashAsync(this IServiceProvider services)
    {
        var logger = services.GetExecutionLogger();
        await using var db = await services.GetRequiredService<IDbContextFactory<AppDbContext>>().CreateDbContextAsync();
        var abandoned = await RunRecorder.MarkAbandonedAsync(db);
        var orphans = await services.GetRequiredService<DockerRuntime>().RemoveOrphansAsync(CancellationToken.None);
        if (abandoned > 0 || orphans is not { Containers: 0, Networks: 0, Volumes: 0 })
        {
            logger.LogWarning(
                "Cleaned up after a previous crash: {Runs} abandoned run(s), {Containers} container(s), " +
                "{Networks} network(s), {Volumes} volume(s)",
                abandoned, orphans.Containers, orphans.Networks, orphans.Volumes);
        }
    }
}
