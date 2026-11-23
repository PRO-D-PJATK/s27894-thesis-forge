using Hephaestus.Core;
using Hephaestus.Orchestrator.Configuration;
using Hephaestus.Orchestrator.Containers;
using Hephaestus.Orchestrator.Execution;
using Hephaestus.Orchestrator.Logging;
using Hephaestus.Orchestrator.Logging.Targets.Clickhouse;
using Hephaestus.Orchestrator.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

if (args is ["--schema", var outPath])
{
    SchemaGenerator.Generate().Save(outPath);
    return 0;
}

var path = args is [var graphPath] ? graphPath : "jobs/example.stategraph";

using var cts = new CancellationTokenSource();
Console.CancelKeyPress += (_, e) =>
{
    e.Cancel = true;
    cts.Cancel();
};

var options = AppConfiguration.Load();
var logPath = Path.GetFullPath(options.Logging.LogPath);
Console.WriteLine(logPath);

await using var db = AppDbContext.Create(options.Postgres.ConnectionString);
await db.Database.MigrateAsync();

var clickhouse = options.Logging.Clickhouse;
if (clickhouse is not null)
{
    await ClickHouseTarget.EnsureTableAsync(clickhouse.ConnectionString, clickhouse.Table);
}

using var factory = LoggerFactory
    .Create(builder => builder
        .AddStructured(log =>
        {
            log.AddConsole().AddJsonFile(logPath);
            if (clickhouse is not null)
            {
                log.AddClickHouse(clickhouse.ConnectionString, clickhouse.Table);
            }
        }));

var logger = factory.CreateLogger<StateGraphExecutor>();
using var runtime = DockerRuntime.Connect(options.Registry.Container, logger);

var abandoned = await RunRecorder.MarkAbandonedAsync(db);
var orphans = await runtime.RemoveOrphansAsync(cts.Token);
if (abandoned > 0 || orphans is not { Containers: 0, Networks: 0, Volumes: 0 })
{
    logger.LogWarning(
        "Cleaned up after a previous crash: {Runs} abandoned run(s), {Containers} container(s), " +
        "{Networks} network(s), {Volumes} volume(s)",
        abandoned, orphans.Containers, orphans.Networks, orphans.Volumes);
}

var context = new StateGraphExecutionContext
{
    Logger = logger,
    MaxParallelism = options.Execution.MaxParallelism,
    DefaultUnitTimeout = options.Execution.DefaultUnitTimeout
};
try
{
    var executor = new StateGraphExecutor(path, context, runtime, db);
    await executor.ExecuteAsync(cts.Token);
    return 0;
}
catch (InvalidDataException e)
{
    logger.LogError("Invalid stategraph {Path}: {Error}", path, e.Message);
    return 2;
}
catch (RunFailedException e)
{
    logger.LogError("{Error}", e.Message);
    return 1;
}
catch (OperationCanceledException)
{
    logger.LogWarning("Run cancelled");
    return 130;
}
