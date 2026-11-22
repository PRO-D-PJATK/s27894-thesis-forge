using Microsoft.Extensions.Logging;

namespace Hephaestus.Core;

public delegate LogLevel? LineClassifier(string line);

public sealed record UnitCommand(IReadOnlyList<string> Command)
{
    public IReadOnlyDictionary<string, string> Env { get; init; } = new Dictionary<string, string>();
    public LineClassifier? ClassifyLine { get; init; }
}
