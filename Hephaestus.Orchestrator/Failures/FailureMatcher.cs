using Hephaestus.Orchestrator.Persistence;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.VectorData;

namespace Hephaestus.Orchestrator.Failures;

public sealed record FailureMatch(ReadOnlyMemory<float> Vector, long? ClusterId, double? Score);

// Matches against individual past occurrences rather than cluster centroids: no centroid upkeep,
// at the cost of chaining (A~B and B~C put A and C together even if they are less alike).
public sealed class FailureMatcher(
    IEmbeddingGenerator<string, Embedding<float>> generator,
    VectorStoreCollection<ulong, FailureVector> vectors,
    double threshold)
{
    private bool _collectionReady;

    public async Task<FailureMatch> MatchAsync(string normalizedText, CancellationToken ct)
    {
        await EnsureCollectionAsync(ct);
        var vector = await generator.GenerateVectorAsync(normalizedText, cancellationToken: ct);

        await foreach (var hit in vectors.SearchAsync(vector, top: 1, cancellationToken: ct))
        {
            if (hit.Score >= threshold)
            {
                return new FailureMatch(vector, hit.Record.ClusterId, hit.Score);
            }
        }

        return new FailureMatch(vector, null, null);
    }

    public Task RememberAsync(FailureOccurrence occurrence, long clusterId, ReadOnlyMemory<float> vector,
        CancellationToken ct) =>
        vectors.UpsertAsync(new FailureVector
        {
            OccurrenceId = (ulong)occurrence.Id,
            ClusterId = clusterId,
            GraphName = occurrence.GraphName,
            UnitName = occurrence.UnitName,
            Embedding = vector
        }, ct);

    private async Task EnsureCollectionAsync(CancellationToken ct)
    {
        if (!_collectionReady)
        {
            await vectors.EnsureCollectionExistsAsync(ct);
            _collectionReady = true;
        }
    }
}
