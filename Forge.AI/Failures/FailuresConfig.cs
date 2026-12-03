using System.ComponentModel.DataAnnotations;

namespace Forge.AI.Failures;

public class FailuresConfig
{
    [Required] public QdrantConfig Qdrant { get; set; } = new();
    [Required] public string ModelDirectory { get; set; } = "models/all-MiniLM-L6-v2";
    [Required] public string ModelUrl { get; set; } =
        "https://huggingface.co/sentence-transformers/all-MiniLM-L6-v2/resolve/main";
    [Range(0.0, 1.0)] public double SimilarityThreshold { get; set; } = 0.85;
    [Range(1, 1000)] public int TailLines { get; set; } = 50;
    [Range(1, 1000)] public int MaxSignalLines { get; set; } = 20;

    public string ModelPath => Path.GetFullPath(ModelDirectory);
}

public class QdrantConfig
{
    [Required] public string Host { get; set; } = "localhost";
    [Range(1, 65535)] public int Port { get; set; } = 6334;
    [Required] public string Collection { get; set; } = "failures";
}
