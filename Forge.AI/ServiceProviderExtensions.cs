using Forge.AI.Failures;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;

namespace Forge.AI;

public static class ServiceProviderExtensions
{
    public static Task EnsureEmbeddingModelAsync(this IServiceProvider services)
    {
        var failures = services.GetRequiredService<FailuresConfig>();
        var logger = services.GetRequiredService<ILogger<OnnxEmbeddingGenerator>>();
        return OnnxEmbeddingGenerator.EnsureModelAsync(failures.ModelPath, failures.ModelUrl, logger);
    }
}
