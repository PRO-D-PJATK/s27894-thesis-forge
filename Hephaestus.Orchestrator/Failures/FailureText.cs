using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;

namespace Hephaestus.Orchestrator.Failures;

// Masks what changes between occurrences of the same failure (times, ids, paths, numbers),
// so repeats share a fingerprint and the embedding focuses on the message itself.
public static partial class FailureText
{
    // Last lines are used only when nothing looked like an error; earlier tail is usually progress noise.
    private const int TailFallbackLines = 15;
    private const int MaxLength = 2000;

    private static readonly (Regex Pattern, string Replacement)[] Masks =
    [
        (Ansi(), ""),
        (IsoTimestamp(), "<ts>"),
        (ClockTime(), "<time>"),
        (Guid(), "<guid>"),
        (TempPath(), "<tmp>"),
        (HexId(), "<hex>"),
        (Number(), "<n>"),
        (Whitespace(), " ")
    ];

    public static string Normalize(FailureReport report)
    {
        var source = report.SignalLines.Count > 0 ? report.SignalLines : report.Tail.TakeLast(TailFallbackLines);
        var lines = source.Select(NormalizeLine).Where(l => l.Length > 0);

        var text = string.Join('\n', DistinctAdjacent(lines.Prepend(report.Summary)));
        return text.Length > MaxLength ? text[..MaxLength] : text;
    }

    public static string NormalizeLine(string line) =>
        Masks.Aggregate(line, (current, mask) => mask.Pattern.Replace(current, mask.Replacement)).Trim();

    public static string Fingerprint(string normalized) =>
        Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(normalized)));

    private static IEnumerable<string> DistinctAdjacent(IEnumerable<string> lines)
    {
        string? previous = null;
        foreach (var line in lines)
        {
            if (line != previous)
            {
                yield return line;
            }

            previous = line;
        }
    }

    [GeneratedRegex(@"\x1B\[[0-9;?]*[ -/]*[@-~]")]
    private static partial Regex Ansi();

    [GeneratedRegex(@"\d{4}-\d{2}-\d{2}[T ]\d{2}:\d{2}:\d{2}(\.\d+)?(Z|[+-]\d{2}:?\d{2})?")]
    private static partial Regex IsoTimestamp();

    [GeneratedRegex(@"\b\d{1,2}:\d{2}:\d{2}(\.\d+)?\b")]
    private static partial Regex ClockTime();

    [GeneratedRegex(@"\b[0-9a-fA-F]{8}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{4}-[0-9a-fA-F]{12}\b")]
    private static partial Regex Guid();

    [GeneratedRegex(@"(/tmp/|/var/folders/|[A-Za-z]:\\Users\\[^\\\s]+\\AppData\\Local\\Temp\\)\S*")]
    private static partial Regex TempPath();

    // Requires a digit so words made only of hex letters, like "defaced", survive.
    [GeneratedRegex(@"\b(?=[0-9a-fA-F]*\d)[0-9a-fA-F]{7,}\b")]
    private static partial Regex HexId();

    [GeneratedRegex(@"\b\d+(\.\d+)?\b")]
    private static partial Regex Number();

    [GeneratedRegex(@"\s+")]
    private static partial Regex Whitespace();
}
