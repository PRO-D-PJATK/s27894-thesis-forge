using System.ComponentModel.DataAnnotations;
using Forge.AI.Analyst;
using Forge.AI.Failures;
using Forge.Data;
using JetBrains.Annotations;

namespace Forge.Orchestrator.Configuration;

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public class AppOptions
{
    public const string SectionName = "Forge";

    [Required] public LoggingConfig Logging { get; set; } = new();
    [Required] public PostgresConfig Postgres { get; set; } = new();
    [Required] public ExecutionConfig Execution { get; set; } = new();
    [Required] public RegistryConfig Registry { get; set; } = new();
    [Required] public FailuresConfig Failures { get; set; } = new();
    [Required] public ChatConfig Chat { get; set; } = new();

    public void Validate()
    {
        foreach (var section in new object[]
                 {
                     this, Logging, Logging.Clickhouse, Postgres, Execution, Registry, Failures, Failures.Qdrant, Chat
                 })
        {
            Validator.ValidateObject(section, new ValidationContext(section), validateAllProperties: true);
        }
    }
}

public class LoggingConfig
{
    [Required] public string LogPath { get; set; } = "logs/app.jsonl";
    [Required] public ClickHouseConfig Clickhouse { get; set; } = new();
}

public class RegistryConfig
{
    [Required] public string Container { get; set; } = "hephaestus-registry";
}

public class ExecutionConfig
{
    [Range(1, 64)] public int MaxParallelism { get; set; } = 4;
    public TimeSpan DefaultUnitTimeout { get; set; } = TimeSpan.FromHours(1);
    [Required] public string JobsDirectory { get; set; } = "jobs";
}
