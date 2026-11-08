using Hephaestus.Demo.Execution;
using LibGit2Sharp;
using Microsoft.Extensions.Logging;

namespace Hephaestus.Demo.ResourceSpecs;

[UnitType("GitClone")]
public class GitCloneSpec : IUnitSpec
{
    public string Name { get; set; } = "GitClone";
    public required string RepoUrl { get; set; }
    public required string LocalPath { get; set; }
    
    public async Task CreateAsync(StateGraphExecutionContext ctx)
    {
        if (Directory.Exists(LocalPath))
        {
            ctx.Logger.LogWarning("{LocalPath} already exists. Deleting...", LocalPath);
            Directory.Delete(LocalPath, true);
        }
        ctx.Logger.LogInformation("Cloning {RepoUrl} to {LocalPath}", RepoUrl, LocalPath);
        var clonedRepoPath = Repository.Clone(RepoUrl, LocalPath);
        ctx.Logger.LogInformation("Repo cloned to {ClonedRepoPath}", clonedRepoPath);
    }
}