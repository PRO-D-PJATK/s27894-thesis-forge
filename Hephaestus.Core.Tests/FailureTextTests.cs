using Hephaestus.Orchestrator.Failures;

namespace Hephaestus.Core.Tests;

public class FailureTextTests
{
    private static FailureReport Report(string[] signal, string[]? tail = null) =>
        new(FailureKind.ExitCode, "Exited with code 1", signal, tail ?? signal);

    [Fact]
    public void Same_failure_with_different_volatile_parts_gets_the_same_fingerprint()
    {
        var first = Report([
            "2026-11-23T12:00:01.123Z ERROR request 3f2504e0-4f89-11d3-9a0c-0305e82c3301 failed",
            "  at /tmp/build-8812/src/App.cs:42 after 1503 ms (commit 9fceb02d)"
        ]);
        var second = Report([
            "2026-11-24T08:15:59.999Z ERROR request 7c9e6679-7425-40de-944b-e07fc1f90ae7 failed",
            "  at /tmp/build-1/src/App.cs:7 after 12 ms (commit 1a2b3c4d5e)"
        ]);

        var a = FailureText.Normalize(first);
        var b = FailureText.Normalize(second);

        Assert.Equal(a, b);
        Assert.Equal(FailureText.Fingerprint(a), FailureText.Fingerprint(b));
    }

    [Fact]
    public void Different_messages_keep_different_fingerprints()
    {
        var a = FailureText.Normalize(Report(["AssertionError: expected 42, got 41"]));
        var b = FailureText.Normalize(Report(["FileNotFoundError: config.yaml"]));

        Assert.NotEqual(FailureText.Fingerprint(a), FailureText.Fingerprint(b));
    }

    [Fact]
    public void Starts_with_the_summary_and_masks_numbers_in_output_only()
    {
        var text = FailureText.Normalize(Report(["expected 42, got 41"]));

        Assert.Equal("Exited with code 1\nexpected <n>, got <n>", text);
    }

    [Fact]
    public void Falls_back_to_the_end_of_the_tail_without_signal_lines()
    {
        var tail = Enumerable.Range(0, 40).Select(i => $"line {(char)('a' + i % 26)}").Append("boom").ToArray();

        var text = FailureText.Normalize(Report([], tail));

        Assert.EndsWith("\nboom", text);
        Assert.Equal(16, text.Split('\n').Length);
    }

    [Fact]
    public void Strips_ansi_colors_and_collapses_repeated_lines()
    {
        var text = FailureText.Normalize(Report(["\e[31merror:\e[0m  disk   full", "error: disk full"]));

        Assert.Equal("Exited with code 1\nerror: disk full", text);
    }
}
