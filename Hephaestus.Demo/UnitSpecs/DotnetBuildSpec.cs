using CliWrap;
using CliWrap.Buffered;
using Hephaestus.Demo.Execution;
using Microsoft.Extensions.Logging;

namespace Hephaestus.Demo.ResourceSpecs;


[UnitType("DotnetBuild")]
public class DotnetBuildSpec : IUnitSpec
{
    public string Name { get; set; } = "DotnetBuild";
    public async Task CreateAsync(StateGraphExecutionContext ctx)
    {
        var result = await Cli.Wrap("dotnet")
            .WithArguments(["build", Solution, "-c", Configuration])
            .WithStandardOutputPipe(PipeTarget.ToDelegate(l => ctx.Logger.LogInformation("[{unit}]{line}", Name ,l)))
            .WithStandardErrorPipe(PipeTarget.ToDelegate(l => ctx.Logger.LogError("[{unit}]{line}", Name ,l)))
            .WithValidation(CommandResultValidation.None)
            .ExecuteAsync();
        if (result is { ExitCode: 0 })
        {
            await Console.Out.WriteLineAsync("Build succeeded.");
        }
        else
        {
            await Console.Out.WriteLineAsync("Build failed.");
            await Console.Out.WriteLineAsync($"Exit Code: {result.ExitCode}");
        }
    }

    public required string Solution { get; set; }
    public string Configuration { get; set; } = "Release";

    public override string ToString() => $"Build {Solution} ({Configuration})";
}