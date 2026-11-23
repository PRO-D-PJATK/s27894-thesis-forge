using Hephaestus.Orchestrator.Containers;
using Hephaestus.Orchestrator.Execution;
using Hephaestus.Orchestrator.Failures;
using Microsoft.Extensions.Logging;

namespace Hephaestus.Core.Tests;

public class FailureCaptureTests
{
    private static OutputLine Out(string text) => new(OutputStream.Stdout, text);
    private static OutputLine Err(string text) => new(OutputStream.Stderr, text);

    [Fact]
    public void Keeps_only_the_last_lines_in_the_tail()
    {
        var capture = new FailureCapture(tailLines: 3, maxSignalLines: 10, hasClassifier: false);
        foreach (var i in Enumerable.Range(1, 5))
        {
            capture.Add(Out($"line {i}"), LogLevel.Information);
        }

        var report = capture.ToReport(FailureKind.ExitCode, "Exited with code 1");

        Assert.Equal(["line 3", "line 4", "line 5"], report.Tail);
    }

    [Fact]
    public void Without_a_classifier_stderr_is_the_signal()
    {
        var capture = new FailureCapture(tailLines: 10, maxSignalLines: 10, hasClassifier: false);
        capture.Add(Out("test_case_4 ... PASSED"), LogLevel.Information);
        capture.Add(Err("test_case_5 ... FAILED"), LogLevel.Information);
        capture.Add(Err("   "), LogLevel.Information);

        Assert.Equal(["test_case_5 ... FAILED"], capture.ToReport(FailureKind.ExitCode, "x").SignalLines);
    }

    [Fact]
    public void With_a_classifier_error_levels_are_the_signal_regardless_of_stream()
    {
        var capture = new FailureCapture(tailLines: 10, maxSignalLines: 10, hasClassifier: true);
        capture.Add(Out("Program.cs(3,1): error CS1002: ; expected"), LogLevel.Error);
        capture.Add(Err("some progress on stderr"), LogLevel.Information);

        Assert.Equal(["Program.cs(3,1): error CS1002: ; expected"],
            capture.ToReport(FailureKind.ExitCode, "x").SignalLines);
    }

    [Fact]
    public void Keeps_the_first_signal_lines_up_to_the_limit()
    {
        var capture = new FailureCapture(tailLines: 10, maxSignalLines: 2, hasClassifier: false);
        foreach (var i in Enumerable.Range(1, 4))
        {
            capture.Add(Err($"error {i}"), LogLevel.Information);
        }

        Assert.Equal(["error 1", "error 2"], capture.ToReport(FailureKind.ExitCode, "x").SignalLines);
    }

    [Fact]
    public void An_exception_replaces_the_signal()
    {
        var capture = new FailureCapture(tailLines: 10, maxSignalLines: 10, hasClassifier: false);
        capture.Add(Err("unrelated"), LogLevel.Information);

        var report = capture.ToReport(FailureKind.Exception, "Could not be run",
            new InvalidOperationException("image not found"));

        Assert.Equal(["InvalidOperationException: image not found"], report.SignalLines);
    }
}
