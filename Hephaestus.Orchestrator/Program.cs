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
using var runtime = DockerRuntime.Connect(logger);
var executor = new StateGraphExecutor(path, new StateGraphExecutionContext { Logger = logger }, runtime) { Db = db };

try
{
    await executor.ExecuteAsync(cts.Token);
    return 0;
}
catch (UnitFailedException e)
{
    logger.LogError("{Error}", e.Message);
    return 1;
}
catch (OperationCanceledException)
{
    logger.LogWarning("Run cancelled");
    return 130;
}
