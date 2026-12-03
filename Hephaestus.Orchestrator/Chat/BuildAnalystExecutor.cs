using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace Hephaestus.Orchestrator.Chat;

public sealed class BuildAnalystExecutor(AIAgent agent) : Executor<List<ChatMessage>>("build-analyst")
{
    public override async ValueTask HandleAsync(List<ChatMessage> messages, IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        await foreach (var update in agent.RunStreamingAsync(messages, cancellationToken: cancellationToken))
        {
            await context.AddEventAsync(new AgentResponseUpdateEvent(Id, update), cancellationToken);
        }
    }
}
