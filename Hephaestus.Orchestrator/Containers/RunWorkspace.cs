using Docker.DotNet;
using Docker.DotNet.Models;

namespace Hephaestus.Orchestrator.Containers;

public sealed class RunWorkspace(IDockerClient docker, string name) : IAsyncDisposable
{
    public string VolumeName => name;
    public string NetworkName => name;

    public async ValueTask DisposeAsync()
    {
        try
        {
            await docker.Networks.DeleteNetworkAsync(NetworkName, CancellationToken.None);
        }
        catch (DockerNetworkNotFoundException)
        {
        }

        await docker.Volumes.RemoveAsync(VolumeName, force: true, CancellationToken.None);
    }
}
