namespace Hephaestus.Core.UnitSpecs;

[UnitType("GitClone")]
[DefaultImage("alpine/git:2.49.1")]
public class GitCloneSpec : IUnitSpec
{
    public string Name { get; set; } = "GitClone";
    public required string RepoUrl { get; set; }
    public string? Branch { get; set; }
    public string Path { get; set; } = "src";
    public bool Shallow { get; set; } = true;

    public UnitCommand Plan() => new([
        "git", "clone",
        .. Branch is null ? [] : new[] { "--branch", Branch },
        .. Shallow ? ["--depth", "1"] : Array.Empty<string>(),
        RepoUrl, Path
    ]);
}
