using System.ComponentModel;
using Hephaestus.Core;
using Hephaestus.Orchestrator.Configuration;
using Hephaestus.Orchestrator.Logging.Targets.Clickhouse;
using Hephaestus.Orchestrator.Persistence;
using Hephaestus.Orchestrator.Web;
using Microsoft.EntityFrameworkCore;

namespace Hephaestus.Orchestrator.Chat;

public sealed class BuildTools(IDbContextFactory<AppDbContext> dbFactory,
    ClickHouseLogReader clickhouse, GraphCatalog graph, ChatConfig chat)
{
    [Description("Gets a run with its units, their status, exit codes and errors.")]
    public async Task<RunDto> GetRun([Description("The run id, e.g. 42")] long runId,
        CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Runs
            .Where(r => r.Id == runId)
            .Select(r => new RunDto
            {
                Id = r.Id,
                GraphName = r.GraphName,
                GraphFile = r.GraphFile,
                Status = r.Status,
                StartedAt = r.StartedAt,
                FinishedAt = r.FinishedAt,
                Error = r.Error,
                Units = r.Units
                    .OrderBy(u => u.Id)
                    .Select(unit => new UnitDto
                    {
                        Id = unit.Id,
                        Name = unit.UnitName,
                        Image = unit.Image,
                        Status = unit.Status,
                        StartedAt = unit.StartedAt,
                        FinishedAt = unit.FinishedAt,
                        Error = unit.Error,
                        ExitCode = unit.ExitCode,
                        ContainerId = unit.ContainerId,
                        Failure = db.FailureOccurrences
                            .Where(o => o.UnitRunId == unit.Id)
                            .Select(o => new UnitFailureDto(o.ClusterId, o.Summary))
                            .FirstOrDefault()
                    })
                    .ToList(),
            })
            .SingleOrDefaultAsync(ct) ?? throw new Exception($"Run {runId} was not found.");
    }
    
    [Description("Gets the last log lines of a specific unit within the specified run, oldest first.")]
    public async Task<string> GetUnitLogs(
        [Description("The run id, e.g. 42")] long runId,
        [Description("The name of the unit")] string unitName,
        [Description("Count of lines to fetch")] int lines,
        CancellationToken ct)
    {
        var tail = await clickhouse.ReadUnitTailAsync(runId, unitName, Math.Clamp(lines, 1, chat.MaxLogLines), ct);
        if (tail.Count == 0)
        {
            return $"No log lines found for unit '{unitName}' in run {runId}.";
        }

        return BuildOutput.Fence(string.Join('\n', tail.Select(line =>
            $"{line.Timestamp:HH:mm:ss.fff} {(line.Stream.Length > 0 ? line.Stream : line.Level)} {line.Message}" +
            (line.Exception.Length > 0 ? "\n" + line.Exception : ""))));
    }

    [Description("Gets a failure cluster: how often this failure happened, when it was first and last seen, " +
                 "and its most recent occurrences with their run ids. Use it to tell new failures from recurring or flaky ones.")]
    public async Task<FailureHistoryDto> GetFailureHistory(
        [Description("The failure cluster id")] long clusterId,
        CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.FailureClusters
            .Where(c => c.Id == clusterId)
            .Select(c => new FailureHistoryDto(
                c.Id,
                c.Title,
                c.OccurrenceCount,
                c.FirstSeenAt,
                c.LastSeenAt,
                c.Occurrences
                    .OrderByDescending(o => o.CreatedAt)
                    .Take(RecentOccurrences)
                    .Select(o => new OccurrenceDto(o.RunId, o.GraphName, o.UnitName, o.Summary, o.Similarity,
                        o.CreatedAt))
                    .ToList()))
            .SingleOrDefaultAsync(ct) ?? throw new Exception($"Failure cluster {clusterId} was not found.");
    }

    [Description("Gets the stategraph XML definition: its units, their images, commands and dependencies.")]
    public async Task<string> GetGraphDefinition(
        [Description("The stategraph file name, e.g. example.stategraph")] string graphFile,
        CancellationToken ct)
        => await File.ReadAllTextAsync(graph.PathOf(graphFile), ct);

    [Description("Gets the most recent runs of a stategraph, newest first, with the units that failed in each. " +
                 "Use it to find when a graph started failing or whether a failure is intermittent.")]
    public async Task<IReadOnlyList<RunSummaryDto>> GetRecentRuns(
        [Description("The stategraph file name, e.g. example.stategraph")] string graphFile,
        [Description("How many runs to return, at most 20")] int count,
        CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        return await db.Runs
            .Where(r => r.GraphFile == graphFile)
            .OrderByDescending(r => r.Id)
            .Take(Math.Clamp(count, 1, MaxRecentRuns))
            .Select(r => new RunSummaryDto(
                r.Id,
                r.Status,
                r.StartedAt,
                r.FinishedAt,
                r.Units
                    .Where(u => u.Status == UnitRunStatus.Failed)
                    .OrderBy(u => u.Id)
                    .Select(u => u.UnitName)
                    .ToList()))
            .ToListAsync(ct);
    }

    [Description("Gets the XML schema of stategraph files: every unit type with its attributes, variables and defaults.")]
    public string GetStategraphSchema() => SchemaGenerator.Generate().ToString();

    private const int RecentOccurrences = 10;
    private const int MaxRecentRuns = 20;
}

public sealed record FailureHistoryDto(
    long ClusterId,
    string Title,
    int OccurrenceCount,
    DateTimeOffset FirstSeenAt,
    DateTimeOffset LastSeenAt,
    IReadOnlyList<OccurrenceDto> RecentOccurrences);

public sealed record OccurrenceDto(
    long RunId,
    string GraphName,
    string UnitName,
    string Summary,
    double? Similarity,
    DateTimeOffset CreatedAt);

public sealed record RunSummaryDto(
    long Id,
    RunStatus Status,
    DateTimeOffset StartedAt,
    DateTimeOffset? FinishedAt,
    IReadOnlyList<string> FailedUnits);

public class RunDto
{
    public long Id { get; set; }
    public string GraphName { get; set; }
    public string? GraphFile { get; set; }
    public RunStatus Status { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public string? Error { get; set; }
    public List<UnitDto> Units { get; set; } = [];
}

public class UnitDto
{
    public long Id { get; set; }
    public string Name { get; set; }
    public string Image { get; set; }
    public UnitRunStatus Status { get; set; }
    public long? ExitCode { get; set; }
    public string? ContainerId { get; set; }
    public DateTimeOffset? StartedAt { get; set; }
    public DateTimeOffset? FinishedAt { get; set; }
    public string? Error { get; set; }
    public UnitFailureDto? Failure { get; set; }
}

public sealed record UnitFailureDto(long? ClusterId, string Summary);