using CommunityToolkit.VectorData.InMemory;
using Hephaestus.Orchestrator.Failures;
using Hephaestus.Orchestrator.Persistence;
using Microsoft.Extensions.AI;

namespace Hephaestus.Core.Tests;

public class FailureMatcherTests
{
    private sealed class FakeGenerator(Dictionary<string, float[]> vectors) : IEmbeddingGenerator<string, Embedding<float>>
    {
        public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<string> values,
            EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default) =>
            Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(
                values.Select(v => new Embedding<float>(Pad(vectors[v])))));

        public object? GetService(Type serviceType, object? serviceKey = null) => null;

        public void Dispose()
        {
        }

        private static float[] Pad(float[] head)
        {
            var vector = new float[FailureVector.Dimensions];
            head.CopyTo(vector, 0);
            return vector;
        }
    }

    private static readonly Dictionary<string, float[]> Vectors = new()
    {
        ["assertion 42"] = [1, 0, 0],
        ["assertion 43"] = [0.95f, 0.31f, 0],
        ["timeout"] = [0, 0, 1]
    };

    private static FailureMatcher Matcher(double threshold = 0.85) =>
        new(new FakeGenerator(Vectors), new InMemoryCollection<ulong, FailureVector>("failures"), threshold);

    private static FailureOccurrence Occurrence(long id) => new()
    {
        Id = id, GraphName = "g", UnitName = "u", Summary = "", SignalText = "", TailText = "",
        NormalizedText = "", Fingerprint = ""
    };

    [Fact]
    public async Task First_failure_matches_nothing()
    {
        var match = await Matcher().MatchAsync("assertion 42", CancellationToken.None);

        Assert.Null(match.ClusterId);
        Assert.Null(match.Score);
    }

    [Fact]
    public async Task Similar_failure_joins_the_cluster_of_its_nearest_neighbour()
    {
        var matcher = Matcher();
        var first = await matcher.MatchAsync("assertion 42", CancellationToken.None);
        await matcher.RememberAsync(Occurrence(1), clusterId: 7, first.Vector, CancellationToken.None);

        var second = await matcher.MatchAsync("assertion 43", CancellationToken.None);

        Assert.Equal(7, second.ClusterId);
        Assert.InRange(second.Score!.Value, 0.94, 0.96);
    }

    [Fact]
    public async Task Dissimilar_failure_starts_a_new_cluster()
    {
        var matcher = Matcher();
        var first = await matcher.MatchAsync("assertion 42", CancellationToken.None);
        await matcher.RememberAsync(Occurrence(1), clusterId: 7, first.Vector, CancellationToken.None);

        var second = await matcher.MatchAsync("timeout", CancellationToken.None);

        Assert.Null(second.ClusterId);
    }

    [Fact]
    public async Task Threshold_decides_what_counts_as_similar()
    {
        var matcher = Matcher(threshold: 0.99);
        var first = await matcher.MatchAsync("assertion 42", CancellationToken.None);
        await matcher.RememberAsync(Occurrence(1), clusterId: 7, first.Vector, CancellationToken.None);

        var second = await matcher.MatchAsync("assertion 43", CancellationToken.None);

        Assert.Null(second.ClusterId);
    }
}
