namespace Hephaestus.Orchestrator.Failures;

public enum FailureKind
{
    ExitCode,
    Timeout,
    Exception
}

public sealed record FailureReport(
    FailureKind Kind,
    string Summary,
    IReadOnlyList<string> SignalLines,
    IReadOnlyList<string> Tail);
