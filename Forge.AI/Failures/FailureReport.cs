using Forge.Data;

namespace Forge.AI.Failures;

public sealed record FailureReport(
    FailureKind Kind,
    string Summary,
    IReadOnlyList<string> SignalLines,
    IReadOnlyList<string> Tail)
{
    public FailureOccurrence ToOccurrence(UnitRun unit, string graphName)
    {
        var normalized = FailureText.Normalize(this);
        return new FailureOccurrence
        {
            UnitRunId = unit.Id,
            RunId = unit.RunId,
            GraphName = graphName,
            UnitName = unit.UnitName,
            Kind = Kind,
            Summary = Summary,
            SignalText = string.Join('\n', SignalLines),
            TailText = string.Join('\n', Tail),
            NormalizedText = normalized,
            Fingerprint = FailureText.Fingerprint(normalized)
        };
    }
}
