using Microsoft.Extensions.VectorData;

namespace Hephaestus.Orchestrator.Failures;

public sealed class FailureVector
{
    public const int Dimensions = 384;

    [VectorStoreKey] public ulong OccurrenceId { get; set; }

    [VectorStoreData(IsIndexed = true)] public long ClusterId { get; set; }

    [VectorStoreData(IsIndexed = true)] public string GraphName { get; set; } = "";

    [VectorStoreData] public string UnitName { get; set; } = "";

    [VectorStoreVector(Dimensions, DistanceFunction = DistanceFunction.CosineSimilarity, IndexKind = IndexKind.Hnsw)]
    public ReadOnlyMemory<float> Embedding { get; set; }
}
