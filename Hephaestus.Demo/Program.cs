using Hephaestus.Demo;
using Hephaestus.Demo.Configuration;
using Hephaestus.Demo.Execution;
using Hephaestus.Demo.Logging;
using Hephaestus.Demo.Logging.Targets.Clickhouse;
using Hephaestus.Demo.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

if (args is ["--schema", var outPath])
{
    SchemaGenerator.Generate().Save(outPath);
    return;
}

const string path = "jobs/example.stategraph";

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

using (var factory = LoggerFactory
           .Create(builder => builder
               .AddStructured(log =>
               {
                   log.AddConsole().AddJsonFile(logPath);
                   if (clickhouse is not null)
                   {
                       log.AddClickHouse(clickhouse.ConnectionString, clickhouse.Table);
                   }
               })))
{
    await new StateGraphExecutorBuilder(path)
        .WithContext(new StateGraphExecutionContext
        {
            UseStdOut = true,
            Logger = factory.CreateLogger<StateGraphExecutionContext>()
        })
        .WithDb(db)
        .ExecuteAsync();
} 
