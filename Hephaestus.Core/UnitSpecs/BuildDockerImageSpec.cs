namespace Hephaestus.Core.UnitSpecs;

[UnitType("BuildDockerImage")]
[DefaultImage("moby/buildkit:v0.23.2-rootless")]
public class BuildDockerImageSpec : IUnitSpec
{
    private const string InlineDockerfileDir = "/tmp/hephaestus-dockerfile";

    private const string BuildScript = """
        if [ -n "$DOCKERFILE_CONTENT" ]; then
          mkdir -p "$3"
          printf '%s\n' "$DOCKERFILE_CONTENT" > "$3/$4"
        fi
        buildctl-daemonless.sh build \
          --frontend dockerfile.v0 \
          --local context="$2" \
          --local dockerfile="$3" \
          --opt filename="$4" \
          --output type=image,name="$1",push=true,registry.insecure=true
        """;

    public string Name { get; set; } = "BuildDockerImage";
    public required string Tag { get; set; }
    public string Context { get; set; } = ".";
    public string? Dockerfile { get; set; }
    public string? DockerfileContent { get; set; }

    public UnitCommand Plan()
    {
        if (Dockerfile is not null && DockerfileContent is not null)
        {
            throw new ArgumentException("set either 'dockerfile' or 'dockerfileContent', not both.");
        }

        var (dockerfileDir, dockerfileName) = DockerfileContent is not null
            ? (InlineDockerfileDir, "Dockerfile")
            : SplitPath(Dockerfile ?? $"{Context.TrimEnd('/')}/Dockerfile");

        return new UnitCommand(["sh", "-ec", BuildScript, "build-image", Tag, Context, dockerfileDir, dockerfileName])
        {
            Env = new Dictionary<string, string>
            {
                ["BUILDKITD_FLAGS"] = "--oci-worker-no-process-sandbox",
                ["DOCKERFILE_CONTENT"] = DockerfileContent ?? ""
            },
            SecurityOptions = ["seccomp=unconfined", "apparmor=unconfined"],
            Network = UnitNetwork.Registry
        };
    }

    private static (string Dir, string Name) SplitPath(string path)
    {
        var normalized = path.Replace('\\', '/');
        var slash = normalized.LastIndexOf('/');
        return slash < 0 ? (".", normalized) : (normalized[..slash], normalized[(slash + 1)..]);
    }
}
