using Docker.DotNet;
using Docker.DotNet.Models;

namespace Hephaestus.Orchestrator.Containers;

public enum OutputStream
{
    Stdout,
    Stderr
}

public sealed record OutputLine(OutputStream Stream, string Text);

public sealed record ContainerExit(long ExitCode, bool TimedOut)
{
    public bool Succeeded => !TimedOut && ExitCode == 0;
}

public sealed class ContainerHandle(IDockerClient docker, string id, TimeSpan? timeout) : IAsyncDisposable
{
    public string Id => id;

    public async Task<ContainerExit> RunAsync(Action<OutputLine> onOutput, CancellationToken ct)
    {
        using var timeoutCts = CancellationTokenSource.CreateLinkedTokenSource(ct);
        if (timeout is { } limit)
        {
            timeoutCts.CancelAfter(limit);
        }

        try
        {
            await docker.Containers.StartContainerAsync(id, new ContainerStartParameters(), timeoutCts.Token);
            await StreamOutputAsync(onOutput, timeoutCts.Token);
            var exit = await docker.Containers.WaitContainerAsync(id, timeoutCts.Token);
            return new ContainerExit(exit.StatusCode, TimedOut: false);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            await KillAsync();
            return new ContainerExit(-1, TimedOut: true);
        }
        catch (OperationCanceledException)
        {
            await KillAsync();
            throw;
        }
    }

    private async Task StreamOutputAsync(Action<OutputLine> onOutput, CancellationToken ct)
    {
        using var stream = await docker.Containers.GetContainerLogsAsync(id,
            new ContainerLogsParameters { Follow = true, ShowStdout = true, ShowStderr = true }, ct);

        var stdout = new LineAssembler(OutputStream.Stdout, onOutput);
        var stderr = new LineAssembler(OutputStream.Stderr, onOutput);
        var buffer = new byte[8192];

        while (true)
        {
            var read = await stream.ReadOutputAsync(buffer, 0, buffer.Length, ct);
            if (read.EOF)
            {
                break;
            }

            var target = read.Target == MultiplexedStream.TargetStream.StandardError ? stderr : stdout;
            target.Append(buffer.AsSpan(0, read.Count));
        }

        stdout.Flush();
        stderr.Flush();
    }

    private async Task KillAsync()
    {
        try
        {
            await docker.Containers.KillContainerAsync(id, new ContainerKillParameters(), CancellationToken.None);
        }
        catch (DockerApiException)
        {
        }
    }

    public async ValueTask DisposeAsync()
    {
        try
        {
            await docker.Containers.RemoveContainerAsync(id,
                new ContainerRemoveParameters { Force = true }, CancellationToken.None);
        }
        catch (DockerContainerNotFoundException)
        {
        }
    }
}
