using System.ClientModel;
using CommunityToolkit.VectorData.Qdrant;
using Forge.AI.Analyst;
using Forge.AI.Failures;
using Forge.Data;
using Forge.Data.Graphs;
using Forge.Data.Logs;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.VectorData;
using OpenAI;
using Qdrant.Client;

namespace Forge.AI;

public static class ServiceCollectionExtensions
{
    public static IServiceCollection AddFailureIntelligence(this IServiceCollection services, FailuresConfig failures)
    {
        // Lazy, because the generator loads the model in its constructor and the model is only
        // downloaded by EnsureEmbeddingModelAsync after the container is built.
        services.AddEmbeddingGenerator<string, Embedding<float>>(_ => new OnnxEmbeddingGenerator(failures.ModelPath))
            .UseLogging();
        return services
            .AddSingleton(failures)
            .AddSingleton<VectorStoreCollection<ulong, FailureVector>>(_ => new QdrantCollection<ulong, FailureVector>(
                new QdrantClient(failures.Qdrant.Host, failures.Qdrant.Port), failures.Qdrant.Collection,
                ownsClient: true))
            .AddSingleton(sp => new FailureMatcher(
                sp.GetRequiredService<IEmbeddingGenerator<string, Embedding<float>>>(),
                sp.GetRequiredService<VectorStoreCollection<ulong, FailureVector>>(),
                failures.SimilarityThreshold))
            .AddSingleton<FailureIndexer>()
            .AddHostedService(sp => sp.GetRequiredService<FailureIndexer>());
    }

    public static IServiceCollection AddBuildAnalyst(this IServiceCollection services, ChatConfig chat)
    {
        var client = new OpenAIClient(new ApiKeyCredential(chat.ApiKey),
            new OpenAIClientOptions { Endpoint = new Uri(chat.Endpoint) });
        services.AddChatClient(client.GetChatClient(chat.Model).AsIChatClient())
            .UseFunctionInvocation()
            .UseLogging();

        return services
            .AddSingleton(sp => new BuildTools(
                sp.GetRequiredService<IDbContextFactory<AppDbContext>>(),
                sp.GetRequiredService<ClickHouseLogReader>(),
                sp.GetRequiredService<GraphCatalog>(),
                chat.MaxLogLines))
            .AddSingleton<BuildChat>();
    }
}
