using System.Text.RegularExpressions;

namespace Hephaestus.Core;

public static partial class CacheName
{
    public const string XsdPattern = "[a-zA-Z0-9][a-zA-Z0-9_.\\-]*";

    public static bool IsValid(string name) => Pattern().IsMatch(name);

    [GeneratedRegex(@"^[a-zA-Z0-9][a-zA-Z0-9_.\-]*$")]
    private static partial Regex Pattern();
}
