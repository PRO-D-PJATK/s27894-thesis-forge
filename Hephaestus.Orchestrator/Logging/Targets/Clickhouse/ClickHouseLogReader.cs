using ClickHouse.Driver.ADO;
using ClickHouse.Driver.Utility;

namespace Hephaestus.Orchestrator.Logging.Targets.Clickhouse;

public sealed record LogLine(DateTime Timestamp, string Level, string Message, string Unit, string Stream, string Exception);

public class ClickHouseLogReader(string connectionString, string table)
{
    public const int PageSize = 5_000;

    public async Task<IReadOnlyList<LogLine>> ReadUnitTailAsync(long runId, string unit, int lineCount,
        CancellationToken ct)
    {
        await using var connection = new ClickHouseConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        
        command.CommandText =
            $"""
             SELECT timestamp, level, message, properties['unit'], properties['stream'], exception
             FROM (
                 SELECT timestamp, level, message, properties, exception
                 FROM {table}
                 WHERE run_id = {"{runId:UInt64}"} AND properties['unit'] = {"{unit:String}"}
                 ORDER BY timestamp DESC
                 LIMIT {"{limit:UInt32}"}
             )
             ORDER BY timestamp
             """;
        command.AddParameter("runId", (ulong)runId);
        command.AddParameter("unit", unit);
        command.AddParameter("limit", (uint)lineCount);
        
        var lines = new List<LogLine>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var timestamp = reader.GetValue(0) switch
            {
                DateTimeOffset dto => dto.UtcDateTime,
                DateTime dt => DateTime.SpecifyKind(dt, DateTimeKind.Utc),
                var other => throw new InvalidCastException($"Unexpected timestamp type {other.GetType()}")
            };
            lines.Add(new LogLine(timestamp, reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.GetString(4), reader.GetString(5)));
        }

        return lines;
    }

    public async Task<IReadOnlyList<LogLine>> ReadAsync(long runId, DateTime since, CancellationToken ct)
    {
        await using var connection = new ClickHouseConnection(connectionString);
        await connection.OpenAsync(ct);
        await using var command = connection.CreateCommand();
        command.CommandText =
            $"""
             SELECT timestamp, level, message, properties['unit'], properties['stream'], exception
             FROM {table}
             WHERE run_id = {"{runId:UInt64}"} AND timestamp >= {"{since:DateTime64(3, 'UTC')}"}
             ORDER BY timestamp
             LIMIT {PageSize}
             """;
        command.AddParameter("runId", (ulong)runId);
        command.AddParameter("since", DateTime.SpecifyKind(since, DateTimeKind.Utc));

        var lines = new List<LogLine>();
        await using var reader = await command.ExecuteReaderAsync(ct);
        while (await reader.ReadAsync(ct))
        {
            var timestamp = reader.GetValue(0) switch
            {
                DateTimeOffset dto => dto.UtcDateTime,
                DateTime dt => DateTime.SpecifyKind(dt, DateTimeKind.Utc),
                var other => throw new InvalidCastException($"Unexpected timestamp type {other.GetType()}")
            };
            lines.Add(new LogLine(timestamp, reader.GetString(1), reader.GetString(2), reader.GetString(3),
                reader.GetString(4), reader.GetString(5)));
        }

        return lines;
    }
}
