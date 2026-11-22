using System.ComponentModel.DataAnnotations;
using JetBrains.Annotations;

namespace Hephaestus.Orchestrator.Configuration;

[UsedImplicitly(ImplicitUseTargetFlags.WithMembers)]
public class AppOptions
{
    public const string SectionName = "Hephaestus";

    [Required] public LoggingConfig Logging { get; set; } = new();
    [Required] public PostgresConfig Postgres { get; set; } = new();

    public void Validate()
    {
        foreach (var section in new object[] { this, Logging, Postgres })
        {
            Validator.ValidateObject(section, new ValidationContext(section), validateAllProperties: true);
        }
        if (Logging.Clickhouse is { } ch)
        {
            Validator.ValidateObject(ch, new ValidationContext(ch), validateAllProperties: true);
        }
    }
}

public class LoggingConfig
{
    [Required] public string LogPath { get; set; } = "logs/app.jsonl";
    public ClickHouseConfig? Clickhouse { get; set; }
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
