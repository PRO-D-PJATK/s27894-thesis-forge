using Hephaestus.Orchestrator.Persistence;
using Microsoft.Agents.AI.Workflows;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.AI;

namespace Hephaestus.Orchestrator.Chat;

public sealed record ChatTurn(long RunId, IReadOnlyList<ChatMessage> History);

public sealed class RunBriefingExecutor(IDbContextFactory<AppDbContext> dbFactory)
    : Executor<GuardedTurn, List<ChatMessage>>("run-briefing")
{
    public override async ValueTask<List<ChatMessage>> HandleAsync(GuardedTurn guarded, IWorkflowContext context,
        CancellationToken cancellationToken = default)
    {
        var turn = guarded.Turn;
        await using var db = await dbFactory.CreateDbContextAsync(cancellationToken);
        var run = await db.Runs.AsNoTracking()
                      .Include(r => r.Units.OrderBy(u => u.Id))
                      .FirstOrDefaultAsync(r => r.Id == turn.RunId, cancellationToken)
                  ?? throw new InvalidOperationException($"Run {turn.RunId} was not found.");
        var failures = await db.FailureOccurrences.AsNoTracking()
            .Include(o => o.Cluster)
            .Where(o => o.RunId == turn.RunId)
            .OrderBy(o => o.Id)
            .ToListAsync(cancellationToken);

        return [new ChatMessage(ChatRole.System, RunBriefing.Format(run, failures)), ..turn.History];
    }
}
