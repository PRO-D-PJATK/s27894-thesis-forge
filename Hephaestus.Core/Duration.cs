using System.Text.RegularExpressions;

namespace Hephaestus.Core;

public static partial class Duration
{
    public const string XsdPattern = @"\d+(s|m|h)";

    public static TimeSpan Parse(string value)
    {
        var match = Pattern().Match(value);
        if (!match.Success)
        {
            throw new FormatException($"'{value}' is not a valid duration. Expected e.g. 30s, 10m, 1h.");
        }

        var amount = int.Parse(match.Groups[1].Value);
        return match.Groups[2].Value switch
        {
            "s" => TimeSpan.FromSeconds(amount),
            "m" => TimeSpan.FromMinutes(amount),
            _ => TimeSpan.FromHours(amount)
        };
    }

    [GeneratedRegex(@"^(\d+)(s|m|h)$")]
    private static partial Regex Pattern();
}
