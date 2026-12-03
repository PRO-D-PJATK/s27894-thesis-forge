using Microsoft.Extensions.AI;
using Microsoft.Extensions.Logging;
using Microsoft.ML.OnnxRuntime;
using Microsoft.ML.Tokenizers;

namespace Forge.AI.Failures;

// Sentence-transformer (BERT-style ONNX export) run in-process: tokenize, take last_hidden_state,
// mean-pool over tokens and L2-normalize, which is how sentence-transformers produces its embeddings.
public sealed class OnnxEmbeddingGenerator : IEmbeddingGenerator<string, Embedding<float>>
{
    public const string ModelFile = "model.onnx";
    public const string VocabFile = "vocab.txt";

    private const int MaxTokens = 256;

    private readonly InferenceSession _session;
    private readonly BertTokenizer _tokenizer;
    private readonly bool _needsTokenTypes;
    private readonly int _dimensions;
    private readonly EmbeddingGeneratorMetadata _metadata;

    public OnnxEmbeddingGenerator(string modelDirectory)
    {
        _session = new InferenceSession(Path.Combine(modelDirectory, ModelFile));
        _tokenizer = BertTokenizer.Create(Path.Combine(modelDirectory, VocabFile));
        _needsTokenTypes = _session.InputMetadata.ContainsKey("token_type_ids");
        _dimensions = _session.OutputMetadata["last_hidden_state"].Dimensions[^1];
        _metadata = new EmbeddingGeneratorMetadata("onnx", null, Path.GetFileName(modelDirectory), _dimensions);
    }

    public Task<GeneratedEmbeddings<Embedding<float>>> GenerateAsync(IEnumerable<string> values,
        EmbeddingGenerationOptions? options = null, CancellationToken cancellationToken = default)
    {
        var embeddings = values.Select(value =>
        {
            cancellationToken.ThrowIfCancellationRequested();
            return new Embedding<float>(Embed(value))
            {
                ModelId = _metadata.DefaultModelId,
                CreatedAt = DateTimeOffset.UtcNow
            };
        });

        return Task.FromResult(new GeneratedEmbeddings<Embedding<float>>(embeddings));
    }

    private float[] Embed(string text)
    {
        var ids = _tokenizer.EncodeToIds(text, addSpecialTokens: true, considerPreTokenization: true,
            considerNormalization: true);
        var tokens = ids.Count <= MaxTokens
            ? ids.Select(i => (long)i).ToArray()
            : ids.Take(MaxTokens - 1).Select(i => (long)i).Append(_tokenizer.SeparatorTokenId).ToArray();

        long[] shape = [1, tokens.Length];
        var inputs = new Dictionary<string, OrtValue>
        {
            ["input_ids"] = OrtValue.CreateTensorValueFromMemory(tokens, shape),
            ["attention_mask"] = OrtValue.CreateTensorValueFromMemory(Enumerable.Repeat(1L, tokens.Length).ToArray(), shape)
        };
        if (_needsTokenTypes)
        {
            inputs["token_type_ids"] = OrtValue.CreateTensorValueFromMemory(new long[tokens.Length], shape);
        }

        try
        {
            using var runOptions = new RunOptions();
            using var outputs = _session.Run(runOptions, inputs, ["last_hidden_state"]);
            var hidden = outputs[0].GetTensorDataAsSpan<float>();

            // Summing is enough for the mean: dividing by the token count doesn't change the direction,
            // and the vector is normalized right after.
            var vector = new float[_dimensions];
            for (var t = 0; t < tokens.Length; t++)
            {
                var token = hidden.Slice(t * _dimensions, _dimensions);
                for (var d = 0; d < _dimensions; d++)
                {
                    vector[d] += token[d];
                }
            }

            var norm = MathF.Sqrt(vector.Sum(v => v * v));
            for (var d = 0; d < _dimensions; d++)
            {
                vector[d] /= norm;
            }

            return vector;
        }
        finally
        {
            foreach (var value in inputs.Values)
            {
                value.Dispose();
            }
        }
    }

    public object? GetService(Type serviceType, object? serviceKey = null) =>
        serviceKey is not null ? null
        : serviceType == typeof(EmbeddingGeneratorMetadata) ? _metadata
        : serviceType.IsInstanceOfType(this) ? this
        : null;

    public void Dispose() => _session.Dispose();

    public static async Task EnsureModelAsync(string modelDirectory, string baseUrl, ILogger logger,
        CancellationToken ct = default)
    {
        Directory.CreateDirectory(modelDirectory);
        using var http = new HttpClient();
        foreach (var (file, remote) in new[] { (ModelFile, "onnx/model.onnx"), (VocabFile, "vocab.txt") })
        {
            var target = Path.Combine(modelDirectory, file);
            if (File.Exists(target))
            {
                continue;
            }

            logger.LogInformation("Downloading embedding model file {File} to {Directory}", remote, modelDirectory);
            var partial = target + ".partial";
            await using (var source = await http.GetStreamAsync($"{baseUrl.TrimEnd('/')}/{remote}", ct))
            await using (var destination = File.Create(partial))
            {
                await source.CopyToAsync(destination, ct);
            }

            File.Move(partial, target, overwrite: true);
        }
    }
}
