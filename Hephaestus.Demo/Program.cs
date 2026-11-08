using Hephaestus.Demo;
using Hephaestus.Demo.Execution;
using Hephaestus.Demo.Logging;
using Microsoft.Extensions.Logging;

if (args is ["--schema", var outPath])
{
    SchemaGenerator.Generate().Save(outPath);
    return;
}

const string path = "jobs/example.stategraph";
var logPath = Path.Join(Directory.GetCurrentDirectory(), "logs", "app.jsonl");
Console.WriteLine(logPath);

using var factory = LoggerFactory
    .Create(builder => builder
        .AddStructured(log => log
            .AddConsole()
            .AddJsonFile(logPath)));

await new StateGraphExecutorBuilder(path)
    .WithContext(new StateGraphExecutionContext
    {
        UseStdOut = true,
        Logger = factory.CreateLogger<StateGraphExecutionContext>()
    })
    .ExecuteAsync();