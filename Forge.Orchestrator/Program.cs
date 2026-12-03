using Forge.AI;
using Forge.Core;
using Forge.Data;
using Forge.Orchestrator.Components;
using Forge.Orchestrator.Configuration;

if (args is ["--schema", var outPath])
{
    SchemaGenerator.Generate().Save(outPath);
    return 0;
}

var options = AppConfiguration.Load();

var web = WebApplication.CreateBuilder(args);
web.Services
    .AddStorage(options.Postgres, options.Logging.Clickhouse, options.Execution.JobsDirectory)
    .AddExecution(options)
    .AddFailureIntelligence(options.Failures)
    .AddBuildAnalyst(options.Chat)
    .AddWebUi();

await using var app = web.Build();
await app.Services.EnsureLogTableAsync();
await app.Services.MigrateDatabaseAsync();
await app.Services.RecoverFromCrashAsync();
await app.Services.EnsureEmbeddingModelAsync();

app.UseAntiforgery();
app.MapStaticAssets();
app.MapRazorComponents<App>().AddInteractiveServerRenderMode();
await app.RunAsync();
return 0;
