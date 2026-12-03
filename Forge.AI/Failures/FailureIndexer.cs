using System.Threading.Channels;
using Forge.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Forge.AI.Failures;

// Assigns recorded failures to clusters off the run's critical path. A single consumer processes them
// one by one, so two similar failures can't both decide they are new and create duplicate clusters.
public sealed class FailureIndexer(
    IDbContextFactory<AppDbContext> dbFactory,
    FailureMatcher matcher,
    ILogger<FailureIndexer> logger) : BackgroundService
{
    private const int MaxTitleLength = 200;
    private static readonly TimeSpan[] RetryDelays = [TimeSpan.FromSeconds(10), TimeSpan.FromMinutes(1)];

    private readonly Channel<(long Id, int Attempt)> _queue = Channel.CreateUnbounded<(long, int)>();

    public void Enqueue(long occurrenceId) => _queue.Writer.TryWrite((occurrenceId, 0));

    protected override async Task ExecuteAsync(CancellationToken ct)
    {
        await RequeueUnindexedAsync(ct);

        await foreach (var (id, attempt) in _queue.Reader.ReadAllAsync(ct))
        {
            try
            {
                await IndexAsync(id, ct);
            }
            catch (Exception e) when (e is not OperationCanceledException)
            {
                if (attempt < RetryDelays.Length)
                {
                    logger.LogWarning(e, "Indexing failure {Occurrence} failed, retrying in {Delay}", id,
                        RetryDelays[attempt]);
                    _ = RetryLaterAsync(id, attempt + 1, RetryDelays[attempt], ct);
                }
                else
                {
                    logger.LogError(e, "Giving up on indexing failure {Occurrence}", id);
                    await MarkFailedAsync(id, ct);
                }
            }
        }
    }

    private async Task IndexAsync(long id, CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var occurrence = await db.FailureOccurrences.FirstOrDefaultAsync(o => o.Id == id, ct);
        if (occurrence is null or { Status: FailureIndexStatus.Indexed })
        {
            return;
        }

        var exactClusterId = await db.FailureOccurrences
            .Where(o => o.Fingerprint == occurrence.Fingerprint && o.ClusterId != null)
            .Select(o => o.ClusterId)
            .FirstOrDefaultAsync(ct);

        FailureCluster? cluster;
        if (exactClusterId is { } clusterId && await db.FailureClusters.FindAsync([clusterId], ct) is { } exact)
        {
            cluster = exact;
            occurrence.Similarity = 1;
        }
        else
        {
            var match = await matcher.MatchAsync(occurrence.NormalizedText, ct);
            cluster = match.ClusterId is { } matchedId ? await db.FailureClusters.FindAsync([matchedId], ct) : null;
            occurrence.Similarity = cluster is null ? null : match.Score;

            if (cluster is null)
            {
                cluster = new FailureCluster
                {
                    Title = TitleOf(occurrence),
                    FirstSeenAt = occurrence.CreatedAt,
                    LastSeenAt = occurrence.CreatedAt
                };
                db.FailureClusters.Add(cluster);
                await db.SaveChangesAsync(ct);
            }

            await matcher.RememberAsync(occurrence, cluster.Id, match.Vector, ct);
        }

        occurrence.ClusterId = cluster.Id;
        occurrence.Status = FailureIndexStatus.Indexed;
        cluster.OccurrenceCount++;
        if (occurrence.CreatedAt > cluster.LastSeenAt)
        {
            cluster.LastSeenAt = occurrence.CreatedAt;
        }

        await db.SaveChangesAsync(ct);
        logger.LogInformation("Failure {Occurrence} of {Unit} assigned to cluster {Cluster} (similarity {Similarity})",
            id, occurrence.UnitName, cluster.Id, occurrence.Similarity);
    }

    private static string TitleOf(FailureOccurrence occurrence)
    {
        var title = occurrence.SignalText.Split('\n').FirstOrDefault(l => !string.IsNullOrWhiteSpace(l))?.Trim()
                    ?? occurrence.Summary;
        return title.Length > MaxTitleLength ? title[..MaxTitleLength] : title;
    }

    private async Task RequeueUnindexedAsync(CancellationToken ct)
    {
        await using var db = await dbFactory.CreateDbContextAsync(ct);
        var ids = await db.FailureOccurrences
            .Where(o => o.Status != FailureIndexStatus.Indexed)
            .OrderBy(o => o.Id)
            .Select(o => o.Id)
            .ToListAsync(ct);

        foreach (var id in ids)
        {
            Enqueue(id);
        }
    }

    private async Task RetryLaterAsync(long id, int attempt, TimeSpan delay, CancellationToken ct)
    {
        try
        {
            await Task.Delay(delay, ct);
            _queue.Writer.TryWrite((id, attempt));
        }
        catch (OperationCanceledException)
        {
        }
    }

    private async Task MarkFailedAsync(long id, CancellationToken ct)
    {
        try
        {
            await using var db = await dbFactory.CreateDbContextAsync(ct);
            await db.FailureOccurrences.Where(o => o.Id == id)
                .ExecuteUpdateAsync(s => s.SetProperty(o => o.Status, FailureIndexStatus.Failed), ct);
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            logger.LogError(e, "Could not mark failure {Occurrence} as failed", id);
        }
    }
}
