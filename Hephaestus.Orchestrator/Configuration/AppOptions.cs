using System.ComponentModel.DataAnnotations;
using JetBrains.Annotations;

namespace Hephaestus.Orchestrator.Configuration;

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public class AppOptions
{
    public const string SectionName = "Hephaestus";

    [Required] public LoggingConfig Logging { get; set; } = new();
    [Required] public PostgresConfig Postgres { get; set; } = new();
    [Required] public ExecutionConfig Execution { get; set; } = new();
    [Required] public RegistryConfig Registry { get; set; } = new();

    public void Validate()
    {
        foreach (var section in new object[] { this, Logging, Logging.Clickhouse, Postgres, Execution, Registry })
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

public class ClickHouseConfig
{
    [Required] public string ConnectionString { get; set; } = "";
    [Required] public string Table { get; set; } = "logs";
}

public class PostgresConfig
{
    [Required] public string ConnectionString { get; set; } = "";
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
