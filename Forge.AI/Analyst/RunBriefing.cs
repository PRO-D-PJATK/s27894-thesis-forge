using System.Globalization;
using System.Text;
using Forge.Data;

namespace Forge.AI.Analyst;

public static class RunBriefing
{
    private const int MaxErrorLength = 2_000;

    public static string Format(Run run, IReadOnlyList<FailureOccurrence> failures)
    {
        var text = new StringBuilder();
        text.AppendLine($"Current run: #{run.Id} of graph \"{run.GraphName}\" ({run.GraphFile ?? "unknown file"})");
        text.AppendLine($"Status: {run.Status}, started {Time(run.StartedAt)}, " +
                        (run.FinishedAt is { } finished
                            ? $"finished {Time(finished)}, took {Duration(run.StartedAt, finished)}"
                            : $"still running for {Duration(run.StartedAt, null)}"));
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

            if (unit.StartedAt is { } unitStarted)
            {
                text.Append($", took {Duration(unitStarted, unit.FinishedAt)}");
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
                    $"since {Time(cluster.FirstSeenAt)}, similarity to it " +
                    (failure.Similarity ?? 0).ToString("0.00", CultureInfo.InvariantCulture),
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

    private static string Duration(DateTimeOffset start, DateTimeOffset? end)
    {
        var span = (end ?? DateTimeOffset.UtcNow) - start;
        return span.TotalMinutes >= 1
            ? span.ToString(@"h\:mm\:ss", CultureInfo.InvariantCulture)
            : span.TotalSeconds.ToString("0.0", CultureInfo.InvariantCulture) + "s";
    }

    private static string Truncate(string text) =>
        text.Length > MaxErrorLength ? text[..MaxErrorLength] + " [truncated]" : text;
}
