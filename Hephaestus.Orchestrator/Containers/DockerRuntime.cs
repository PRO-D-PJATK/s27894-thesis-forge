using Docker.DotNet;
using Docker.DotNet.Models;
using Microsoft.Extensions.Logging;
using CacheMount = Hephaestus.Core.CacheMount;
using ContainerSpec = Hephaestus.Core.ContainerSpec;

namespace Hephaestus.Orchestrator.Containers;

public sealed record OrphanCleanup(int Containers, int Networks, int Volumes);

public sealed class DockerRuntime(IDockerClient docker, ILogger logger) : IDisposable
{
    public const string RunLabel = "hephaestus.run";
    public const string UnitLabel = "hephaestus.unit";
    public const string CacheLabel = "hephaestus.cache";

    public static DockerRuntime Connect(ILogger logger) => new(new DockerClientBuilder().Build(), logger);

    public async Task<RunWorkspace> CreateWorkspaceAsync(IDictionary<string, string> labels, CancellationToken ct)
    {
        var name = $"heph-{Guid.NewGuid():N}"[..17];
        await docker.Volumes.CreateAsync(new VolumesCreateParameters { Name = name, Labels = labels }, ct);
        await docker.Networks.CreateNetworkAsync(new NetworksCreateParameters { Name = name, Labels = labels }, ct);
        return new RunWorkspace(docker, name);
    }

    public async Task<ContainerHandle> CreateAsync(
        ContainerSpec spec, RunWorkspace workspace, IDictionary<string, string> labels, CancellationToken ct)
    {
        await EnsureImageAsync(spec.Image, ct);

        var mounts = new List<Mount>
        {
            new() { Type = "volume", Source = workspace.VolumeName, Target = ContainerSpec.WorkspacePath }
        };
        foreach (var cache in spec.Caches)
        {
            mounts.Add(new Mount { Type = "volume", Source = await EnsureCacheAsync(cache, ct), Target = cache.Path });
        }

        var created = await docker.Containers.CreateContainerAsync(new CreateContainerParameters
        {
            Image = spec.Image,
            Entrypoint = [.. spec.Command],
            WorkingDir = spec.WorkingDir,
            Env = spec.Env.Select(kv => $"{kv.Key}={kv.Value}").ToList(),
            Labels = labels,
            AttachStdout = true,
            AttachStderr = true,
            Tty = false,
            HostConfig = new HostConfig { Mounts = mounts, NetworkMode = workspace.NetworkName }
        }, ct);

        return new ContainerHandle(docker, created.ID, spec.Timeout);
    }

    public async Task<OrphanCleanup> RemoveOrphansAsync(CancellationToken ct)
    {
        var filter = new Dictionary<string, IDictionary<string, bool>>
        {
            ["label"] = new Dictionary<string, bool> { [RunLabel] = true }
        };

        var containers = await docker.Containers.ListContainersAsync(
            new ContainersListParameters { All = true, Filters = filter }, ct);
        foreach (var container in containers)
        {
            await docker.Containers.RemoveContainerAsync(container.ID, new ContainerRemoveParameters { Force = true }, ct);
        }

        var networks = await docker.Networks.ListNetworksAsync(new NetworksListParameters { Filters = filter }, ct);
        foreach (var network in networks)
        {
            await docker.Networks.DeleteNetworkAsync(network.ID, ct);
        }

        var volumes = (await docker.Volumes.ListAsync(new VolumesListParameters { Filters = filter }, ct)).Volumes ?? [];
        foreach (var volume in volumes)
        {
            await docker.Volumes.RemoveAsync(volume.Name, force: true, ct);
        }

        return new OrphanCleanup(containers.Count, networks.Count, volumes.Count);
    }

    private async Task<string> EnsureCacheAsync(CacheMount cache, CancellationToken ct)
    {
        var name = $"heph-cache-{cache.Name}";
        await docker.Volumes.CreateAsync(new VolumesCreateParameters
        {
            Name = name,
            Labels = new Dictionary<string, string> { [CacheLabel] = cache.Name }
        }, ct);
        return name;
    }

    private async Task EnsureImageAsync(string image, CancellationToken ct)
    {
        try
        {
            await docker.Images.InspectImageAsync(image, ct);
            return;
        }
        catch (DockerImageNotFoundException)
        {
        }

        logger.LogInformation("Pulling image {Image}", image);
        var (repository, tag) = ImageReference.Split(image);
        await docker.Images.CreateImageAsync(
            new ImagesCreateParameters { FromImage = repository, Tag = tag },
            null, new Progress<JSONMessage>(), ct);
    }

    public void Dispose() => docker.Dispose();
}
