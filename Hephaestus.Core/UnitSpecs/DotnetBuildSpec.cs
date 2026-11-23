using System.Text.RegularExpressions;
using Microsoft.Extensions.Logging;

namespace Hephaestus.Core.UnitSpecs;

[UnitType("DotnetBuild")]
[DefaultImage("mcr.microsoft.com/dotnet/sdk:10.0")]
public partial class DotnetBuildSpec : IUnitSpec
{
    public string Name { get; set; } = "DotnetBuild";
    public required string Project { get; set; }
    public string Configuration { get; set; } = "Release";
    public string? PublishTo { get; set; }

    public UnitCommand Plan() => new([
        "dotnet", PublishTo is null ? "build" : "publish", Project,
        "--configuration", Configuration,
        "--nologo",
        .. PublishTo is null ? [] : new[] { "--output", PublishTo }
    ])
    {
        Env = new Dictionary<string, string>
        {
            ["DOTNET_CLI_TELEMETRY_OPTOUT"] = "1",
            ["DOTNET_NOLOGO"] = "1"
        },
        Caches = [new CacheMount("nuget", "/root/.nuget/packages")],
        ClassifyLine = ClassifyMsBuildLine
    };

    private static LogLevel? ClassifyMsBuildLine(string line)
    {
        var match = MsBuildDiagnostic().Match(line);
        if (!match.Success)
        {
            return null;
        }

        return match.Groups[1].Value == "error" ? LogLevel.Error : LogLevel.Warning;
    }

    [GeneratedRegex(@":\s(error|warning)\s[A-Z]+\d+\s?:")]
    private static partial Regex MsBuildDiagnostic();
}
