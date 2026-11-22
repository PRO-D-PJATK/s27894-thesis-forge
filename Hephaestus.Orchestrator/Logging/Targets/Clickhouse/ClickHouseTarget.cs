using ClickHouse.Driver;
using Microsoft.Extensions.Logging;

namespace Hephaestus.Orchestrator.Logging.Targets.Clickhouse;

public class ClickHouseTarget(string connectionString, string table) : ILogTarget
{
    private static readonly string[] Columns =
    [
        "timestamp", "run_id", "level", "category", "event_id", "template", "message", "properties", "exception"
    ];
    
    private readonly ClickHouseClient _client = new(connectionString);

    public static async Task EnsureTableAsync(string connectionString, string table, CancellationToken ct = default)
    {
        if (!System.Text.RegularExpressions.Regex.IsMatch(table, @"^[A-Za-z_][A-Za-z0-9_]*$"))
        {
            throw new ArgumentException($"Invalid ClickHouse table name '{table}'.", nameof(table));
        }

        var ddlPath = Path.Combine(AppContext.BaseDirectory, "Logging", "Targets", "Clickhouse", "ddl", "CREATE.sql");
        var sql = (await File.ReadAllTextAsync(ddlPath, ct)).Replace("{table}", table);

        using var client = new ClickHouseClient(connectionString);
        await client.ExecuteNonQueryAsync(sql, cancellationToken: ct);
    }

    public async ValueTask WriteAsync(IReadOnlyList<LogEvent> batch, CancellationToken ct)
    {
        var rows = batch.Select(e => new object[]
        {
            e.Timestamp.UtcDateTime,
            e.Properties.TryGetValue("run_id", out var runId) && runId is long id ? (ulong)id : 0UL,
            e.Level.ToString(),
            e.Category,
            e.EventId.Id,
            e.MessageTemplate ?? "",
            e.Message,
            e.Properties.ToDictionary(p => p.Key, p => p.Value?.ToString() ?? ""),
            e.Exception?.ToString() ?? ""
        });
        
        await _client.InsertBinaryAsync(table, Columns, rows, cancellationToken: ct);
    }

    public ValueTask DisposeAsync()
    {
        _client.Dispose();
        return ValueTask.CompletedTask;
    }
}
