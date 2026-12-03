using System.Text;
using Hephaestus.Orchestrator.Persistence;
using Hephaestus.Orchestrator.Web;

namespace Hephaestus.Orchestrator.Chat;

public static class RunBriefing
{
    private const int MaxErrorLength = 2_000;

    public static string Format(Run run, IReadOnlyList<FailureOccurrence> failures)
    {
        var text = new StringBuilder();
        text.AppendLine($"Current run: #{run.Id} of graph \"{run.GraphName}\" ({run.GraphFile ?? "unknown file"})");
        text.AppendLine($"Status: {run.Status}, started {Time(run.StartedAt)}, " +
                        (run.FinishedAt is { } finished
                            ? $"finished {Time(finished)}, took {StatusStyle.Duration(run.StartedAt, finished)}"
                            : $"still running for {StatusStyle.Duration(run.StartedAt, null)}"));
        if (run.Error is { } error)
        {
            text.AppendLine("Run error:");
            text.AppendLine(BuildOutput.Fence(Truncate(error)));
        }

        text.AppendLine();
        text.AppendLine("Units in execution order:");
        foreach (var unit in run.Units)
        {
            text.Append($"- {unit.UnitName} [{unit.Status}] image {unit.Image}");
            if (unit.ExitCode is { } exit)
            {
                text.Append($", exit code {exit}");
            }

            if (unit.StartedAt is not null)
            {
                text.Append($", took {StatusStyle.Duration(unit.StartedAt, unit.FinishedAt)}");
            }

            text.AppendLine();
            if (unit.Error is { } unitError)
            {
                text.AppendLine(BuildOutput.Fence(Truncate(unitError)));
            }
        }

        foreach (var failure in failures)
        {
            text.AppendLine();
            text.AppendLine($"Failure in unit {failure.UnitName}: {failure.Summary}");
            text.AppendLine(failure switch
            {
                { Cluster: { } cluster } =>
                    $"Failure cluster #{cluster.Id}, seen {cluster.OccurrenceCount} time(s) " +
                    $"since {Time(cluster.FirstSeenAt)}, similarity to it {failure.Similarity:0.00}",
                { Status: FailureIndexStatus.Pending } => "Not yet matched against earlier failures.",
                _ => "Could not be matched against earlier failures."
            });
            if (!string.IsNullOrWhiteSpace(failure.SignalText))
            {
                text.AppendLine("Error lines:");
                text.AppendLine(BuildOutput.Fence(failure.SignalText));
            }
        }

        return text.ToString();
    }

    private static string Time(DateTimeOffset time) => time.UtcDateTime.ToString("u");

    private static string Truncate(string text) =>
        text.Length > MaxErrorLength ? text[..MaxErrorLength] + " [truncated]" : text;
}
