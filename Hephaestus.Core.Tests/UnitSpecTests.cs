using System.Xml.Linq;
using Hephaestus.Core.UnitSpecs;
using Microsoft.Extensions.Logging;

namespace Hephaestus.Core.Tests;

public class UnitSpecTests
{
    private static BoundUnit ParseSingle(string unit) =>
        StateGraphLoader.Parse(XDocument.Parse($"<stategraph name=\"test\"><units>{unit}</units></stategraph>"))
            .Units.Single();

    [Theory]
    [InlineData("/src/Program.cs(3,1): error CS1002: ; expected [/src/App.csproj]", LogLevel.Error)]
    [InlineData("/src/App.csproj : warning NU1903: Package has a known vulnerability", LogLevel.Warning)]
    [InlineData("  Restored /src/App.csproj (in 80 ms).", null)]
    [InlineData("    0 Error(s)", null)]
    public void DotnetBuild_classifies_msbuild_diagnostics(string line, LogLevel? expected)
    {
        var classify = new DotnetBuildSpec { Project = "App.csproj" }.Plan().ClassifyLine!;

        Assert.Equal(expected, classify(line));
    }

    [Fact]
    public void DotnetBuild_publishes_only_when_publishTo_is_set()
    {
        Assert.Equal(["dotnet", "build", "App.csproj", "--configuration", "Release", "--nologo"],
            new DotnetBuildSpec { Project = "App.csproj" }.Plan().Command);
        Assert.Equal(["dotnet", "publish", "App.csproj", "--configuration", "Release", "--nologo", "--output", "out"],
            new DotnetBuildSpec { Project = "App.csproj", PublishTo = "out" }.Plan().Command);
    }

    [Fact]
    public void BuildDockerImage_rejects_both_dockerfile_sources_at_load_time()
    {
        var error = Assert.Throws<InvalidDataException>(() => ParseSingle("""
            <BuildDockerImage name="img">
                <variables tag="localhost:5000/app:1" dockerfile="Dockerfile" dockerfileContent="FROM scratch"/>
            </BuildDockerImage>
            """));

        Assert.Contains("not both", error.Message);
    }

    [Fact]
    public void BuildDockerImage_runs_on_registry_network_and_resolves_default_dockerfile()
    {
        var spec = ParseSingle("""<BuildDockerImage name="img"><variables tag="localhost:5000/app:1" context="publish"/></BuildDockerImage>""")
            .ToContainerSpec();

        Assert.Equal(UnitNetwork.Registry, spec.Network);
        Assert.Equal(["localhost:5000/app:1", "publish", "publish", "Dockerfile"], spec.Command!.Skip(4));
    }

    [Fact]
    public void RunImage_keeps_image_entrypoint_and_working_dir()
    {
        var spec = ParseSingle("""<RunImage name="run" image="localhost:5000/app:1"/>""").ToContainerSpec();

        Assert.Null(spec.Command);
        Assert.Null(spec.WorkingDir);
        Assert.True(spec.AlwaysPull);
    }
}
