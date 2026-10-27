namespace Hephaestus.Demo;

public interface ResourceSpec
{
    public string Name { get; set; }
    public Task ExecuteAsync();
}

[AttributeUsage(AttributeTargets.Class, Inherited = false)]
public sealed class ResourceTypeAttribute(string name) : Attribute
{
    public string Name { get; } = name;
}

[ResourceType("DotnetBuild")]
public class DotnetBuildSpec : ResourceSpec
{
    public string Name { get; set; } = "DotnetBuild";
    public async Task ExecuteAsync()
    {
        await Console.Out.WriteLineAsync($"Building {Solution}...");
        await Task.Delay(TimeSpan.FromSeconds(5));
        await Console.Out.WriteLineAsync($"Build completed!");
    }

    public required string Solution { get; set; }
    public string Configuration { get; set; } = "Release";

    public override string ToString() => $"Build {Solution} ({Configuration})";
}
