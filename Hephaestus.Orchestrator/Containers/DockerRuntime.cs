using Docker.DotNet;
using Docker.DotNet.Models;
using Microsoft.Extensions.Logging;
using ContainerSpec = Hephaestus.Core.ContainerSpec;

namespace Hephaestus.Orchestrator.Containers;

public sealed class DockerRuntime(IDockerClient docker, ILogger logger) : IDisposable
{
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
            HostConfig = new HostConfig
            {
                Mounts =
                [
                    new Mount { Type = "volume", Source = workspace.VolumeName, Target = ContainerSpec.WorkspacePath }
                ],
                NetworkMode = workspace.NetworkName
            }
        }, ct);

        return new ContainerHandle(docker, created.ID, spec.Timeout);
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
