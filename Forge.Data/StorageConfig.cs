using System.ComponentModel.DataAnnotations;

namespace Forge.Data;

public class PostgresConfig
{
    [Required] public string ConnectionString { get; set; } = "";
}

public class ClickHouseConfig
{
    [Required] public string ConnectionString { get; set; } = "";
    [Required] public string Table { get; set; } = "logs";
}
