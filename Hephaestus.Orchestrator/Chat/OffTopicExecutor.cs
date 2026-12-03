using Microsoft.Agents.AI;
using Microsoft.Agents.AI.Workflows;
using Microsoft.Extensions.AI;

namespace Hephaestus.Orchestrator.Chat;

public sealed class OffTopicExecutor() : Executor<GuardedTurn>("off-topic")
{
    private const string Reply =
        "I can only help with this build run and with how Forge works: its state, what failed and why, its logs, " +
        "the stategraph, and how it compares to earlier runs. Try asking why a unit failed or what changed since the last green run.";

    public override async ValueTask HandleAsync(GuardedTurn turn, IWorkflowContext context,
        CancellationToken cancellationToken = default)
        => await context.AddEventAsync(
            new AgentResponseUpdateEvent(Id, new AgentResponseUpdate(ChatRole.Assistant, Reply)), cancellationToken);
}
