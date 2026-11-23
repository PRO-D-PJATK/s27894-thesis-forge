using System.Numerics.Tensors;
using Hephaestus.Orchestrator.Failures;
using Microsoft.Extensions.AI;
using Xunit.Abstractions;

namespace Hephaestus.Core.Tests;

// Runs against the real model, which the orchestrator downloads on its first start.
// Without it these tests pass vacuously, since xunit v2 has no runtime skip.
public class EmbeddingSimilarityTests(ITestOutputHelper output)
{
    private static readonly string ModelDirectory = Path.GetFullPath(Path.Combine(
        AppContext.BaseDirectory, "..", "..", "..", "..", "Hephaestus.Orchestrator", "models", "all-MiniLM-L6-v2"));

    private static readonly Lazy<OnnxEmbeddingGenerator?> Generator = new(() =>
        File.Exists(Path.Combine(ModelDirectory, OnnxEmbeddingGenerator.ModelFile))
            ? new OnnxEmbeddingGenerator(ModelDirectory)
            : null);

    private async Task<float?> SimilarityAsync(string a, string b)
    {
        if (Generator.Value is not { } generator)
        {
            output.WriteLine($"Model not found in {ModelDirectory}");
            return null;
        }

        var embeddings = await generator.GenerateAsync([Normalize(a), Normalize(b)]);
        var similarity = TensorPrimitives.CosineSimilarity(embeddings[0].Vector.Span, embeddings[1].Vector.Span);
        output.WriteLine($"similarity {similarity:0.000}");
        return similarity;
    }

    private static string Normalize(string signal) =>
        FailureText.Normalize(new FailureReport(FailureKind.ExitCode, "Exited with code 1", signal.Split('\n'), []));

    [Fact]
    public async Task Same_error_with_different_details_is_similar()
    {
        var similarity = await SimilarityAsync(
            "test_case_5 ... FAILED\nAssertionError: expected 42, got 41",
            "test_case_9 ... FAILED\nAssertionError: expected answer to equal 42, got 40");

        if (similarity is { } s)
        {
            Assert.True(s > 0.85, $"similarity {s}");
        }
    }

    [Fact]
    public async Task Unrelated_errors_are_not_similar()
    {
        var similarity = await SimilarityAsync(
            "AssertionError: expected 42, got 41",
            "cat: can't open 'missing.txt': No such file or directory");

        if (similarity is { } s)
        {
            Assert.True(s < 0.85, $"similarity {s}");
        }
    }
}
