namespace Hephaestus.Demo.ResourceSpecs;

[ResourceType("DotnetBuild")]
public class DotnetBuildSpec : ResourceSpec
{
    public string Name { get; set; } = "DotnetBuild";
    public async Task CreateAsync()
    {
        await Console.Out.WriteLineAsync($"Building {Solution}...");
        await Task.Delay(TimeSpan.FromSeconds(5));
        await Console.Out.WriteLineAsync($"Build completed!");
    }

    public required string Solution { get; set; }
    public string Configuration { get; set; } = "Release";

    public override string ToString() => $"Build {Solution} ({Configuration})";
}