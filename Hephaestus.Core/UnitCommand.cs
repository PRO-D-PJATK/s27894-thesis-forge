using Microsoft.Extensions.Logging;

namespace Hephaestus.Core;

public delegate LogLevel? LineClassifier(string line);

public sealed record CacheMount(string Name, string Path);

public enum UnitNetwork
{
    Run,
    Registry
}

public sealed record UnitCommand(IReadOnlyList<string>? Command)
{
    public static UnitCommand ImageDefault => new((IReadOnlyList<string>?)null);

    public bool UsesImageDefault => Command is null;
    public IReadOnlyDictionary<string, string> Env { get; init; } = new Dictionary<string, string>();
    public IReadOnlyList<CacheMount> Caches { get; init; } = [];
    public IReadOnlyList<string> SecurityOptions { get; init; } = [];
    public UnitNetwork Network { get; init; } = UnitNetwork.Run;
    public bool AlwaysPull { get; init; }
    public LineClassifier? ClassifyLine { get; init; }
}
