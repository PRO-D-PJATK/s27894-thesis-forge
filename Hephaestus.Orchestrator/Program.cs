using System.ClientModel;
using Hephaestus.Core;
using Hephaestus.Orchestrator.Chat;
using Hephaestus.Orchestrator.Components;
using Hephaestus.Orchestrator.Configuration;
using Hephaestus.Orchestrator.Containers;
using CommunityToolkit.VectorData.Qdrant;
using Hephaestus.Orchestrator.Execution;
using Hephaestus.Orchestrator.Failures;
using Hephaestus.Orchestrator.Logging;
using Hephaestus.Orchestrator.Logging.Targets.Clickhouse;
using Hephaestus.Orchestrator.Persistence;
using Hephaestus.Orchestrator.Web;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;
using MudBlazor.Services;
using OpenAI;
using Qdrant.Client;

if (args is ["--schema", var outPath])
{
    SchemaGenerator.Generate().Save(outPath);
    return 0;
}

var options = AppConfiguration.Load();
var postgres = options.Postgres.ConnectionString;
var clickhouse = options.Logging.Clickhouse;
var failures = options.Failures;
var modelDirectory = Path.GetFullPath(failures.ModelDirectory);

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

await OnnxEmbeddingGenerator.EnsureModelAsync(modelDirectory, failures.ModelUrl, logger);

var web = WebApplication.CreateBuilder(args);
web.Services
    .AddSingleton(options)
    .AddSingleton(runtime)
    .AddSingleton(new StateGraphExecutionContext
    {
        Logger = logger,
        MaxParallelism = options.Execution.MaxParallelism,
        DefaultUnitTimeout = options.Execution.DefaultUnitTimeout,
        FailureTailLines = failures.TailLines,
        FailureMaxSignalLines = failures.MaxSignalLines
    })
    .AddSingleton(new ClickHouseLogReader(clickhouse.ConnectionString, clickhouse.Table))
    .AddSingleton<VectorStoreCollection<ulong, FailureVector>>(_ => new QdrantCollection<ulong, FailureVector>(
        new QdrantClient(failures.Qdrant.Host, failures.Qdrant.Port), failures.Qdrant.Collection, ownsClient: true))
    .AddSingleton(sp => new FailureMatcher(
        sp.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>(),
        sp.GetRequiredService<VectorStoreCollection<ulong, FailureVector>>(),
        failures.SimilarityThreshold))
    .AddSingleton<FailureIndexer>()
    .AddHostedService(sp => sp.GetRequiredService<FailureIndexer>())
    .AddSingleton<GraphCatalog>()
    .AddSingleton(options.Chat)
    .AddSingleton<BuildTools>()
    .AddSingleton<BuildChat>()
    .AddSingleton<RunLauncher>()
    .AddHostedService(sp => sp.GetRequiredService<RunLauncher>())
    .AddDbContextFactory<AppDbContext>(o => o.UseNpgsql(postgres))
    .AddMudServices()
    .AddRazorComponents()
    .AddInteractiveServerComponents();
web.Services.AddEmbeddingGenerator(new OnnxEmbeddingGenerator(modelDirectory)).UseLogging();
web.Services.AddChatClient(new OpenAIClient(
            new ApiKeyCredential(options.Chat.ApiKey),
            new OpenAIClientOptions
            {
                Endpoint = new Uri(options.Chat.Endpoint),
            })
        .GetChatClient(options.Chat.Model)
        .AsIChatClient())
    .UseFunctionInvocation()
    .UseLogging();

await using var app = web.Build();
app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
await app.RunAsync();
return 0;
