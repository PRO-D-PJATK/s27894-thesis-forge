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

public class FailuresConfig
{
    [Required] public QdrantConfig Qdrant { get; set; } = new();
    [Required] public string ModelDirectory { get; set; } = "models/all-MiniLM-L6-v2";
    [Required] public string ModelUrl { get; set; } =
        "https://huggingface.co/sentence-transformers/all-MiniLM-L6-v2/resolve/main";
    [Range(0.0, 1.0)] public double SimilarityThreshold { get; set; } = 0.85;
    [Range(1, 1000)] public int TailLines { get; set; } = 50;
    [Range(1, 1000)] public int MaxSignalLines { get; set; } = 20;
}

public class QdrantConfig
{
    [Required] public string Host { get; set; } = "localhost";
    [Range(1, 65535)] public int Port { get; set; } = 6334;
    [Required] public string Collection { get; set; } = "failures";
}

public class ChatConfig
{
    [Required] public string Endpoint { get; set; } = "https://api.groq.com/openai/v1";
    [Required] public string Model { get; set; } = "openai/gpt-oss-120b";
    [Required] public string ApiKey { get; set; } = "";
    [Range(1, 1000)] public int MaxLogLines { get; set; } = 50;
}
