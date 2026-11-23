using Hephaestus.Core;
using Hephaestus.Orchestrator.Components;
using Hephaestus.Orchestrator.Configuration;
using Hephaestus.Orchestrator.Containers;
using Hephaestus.Orchestrator.Execution;
using Hephaestus.Orchestrator.Logging;
using Hephaestus.Orchestrator.Logging.Targets.Clickhouse;
using Hephaestus.Orchestrator.Persistence;
using Hephaestus.Orchestrator.Web;
using Microsoft.EntityFrameworkCore;
using MudBlazor.Services;

if (args is ["--schema", var outPath])
{
    SchemaGenerator.Generate().Save(outPath);
    return 0;
}

var options = AppConfiguration.Load();
var postgres = options.Postgres.ConnectionString;
var clickhouse = options.Logging.Clickhouse;

await ClickHouseTarget.EnsureTableAsync(clickhouse.ConnectionString, clickhouse.Table);

using var executionLogs = LoggerFactory.Create(builder => builder
    .AddStructured(log => log
        .AddConsole()
        .AddJsonFile(Path.GetFullPath(options.Logging.LogPath))
        .AddClickHouse(clickhouse.ConnectionString, clickhouse.Table)));
var logger = executionLogs.CreateLogger<StateGraphExecutor>();
using var runtime = DockerRuntime.Connect(options.Registry.Container, logger);

await using (var db = AppDbContext.Create(postgres))
{
    await db.Database.MigrateAsync();
    var abandoned = await RunRecorder.MarkAbandonedAsync(db);
    var orphans = await runtime.RemoveOrphansAsync(CancellationToken.None);
    if (abandoned > 0 || orphans is not { Containers: 0, Networks: 0, Volumes: 0 })
    {
        logger.LogWarning(
            "Cleaned up after a previous crash: {Runs} abandoned run(s), {Containers} container(s), " +
            "{Networks} network(s), {Volumes} volume(s)",
            abandoned, orphans.Containers, orphans.Networks, orphans.Volumes);
    }
}

var web = WebApplication.CreateBuilder(args);
web.Services
    .AddSingleton(options)
    .AddSingleton(runtime)
    .AddSingleton(new StateGraphExecutionContext
    {
        Logger = logger,
        MaxParallelism = options.Execution.MaxParallelism,
        DefaultUnitTimeout = options.Execution.DefaultUnitTimeout
    })
    .AddSingleton(new ClickHouseLogReader(clickhouse.ConnectionString, clickhouse.Table))
    .AddSingleton<GraphCatalog>()
    .AddSingleton<RunLauncher>()
    .AddHostedService(sp => sp.GetRequiredService<RunLauncher>())
    .AddDbContextFactory<AppDbContext>(o => o.UseNpgsql(postgres))
    .AddMudServices()
    .AddRazorComponents()
    .AddInteractiveServerComponents();

await using var app = web.Build();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
await app.RunAsync();
return 0;
