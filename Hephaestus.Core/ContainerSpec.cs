namespace Hephaestus.Core;

public sealed record ContainerSpec(
    string Image,
    IReadOnlyList<string>? Command,
    IReadOnlyDictionary<string, string> Env,
    IReadOnlyList<CacheMount> Caches,
    string? WorkingDir,
    TimeSpan? Timeout,
    LineClassifier? ClassifyLine)
{
    public const string WorkspacePath = "/workspace";

    public IReadOnlyList<string> SecurityOptions { get; init; } = [];
    public UnitNetwork Network { get; init; } = UnitNetwork.Run;
    public bool AlwaysPull { get; init; }
}
