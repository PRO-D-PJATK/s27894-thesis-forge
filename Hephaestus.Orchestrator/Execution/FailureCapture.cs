using Hephaestus.Orchestrator.Containers;
using Hephaestus.Orchestrator.Failures;
using Microsoft.Extensions.Logging;

namespace Hephaestus.Orchestrator.Execution;

// Keeps what a unit printed so a failure can be explained by its output rather than just its exit code.
// Without a classifier we can't tell errors from noise, so stderr is the best signal available.
public sealed class FailureCapture(int tailLines, int maxSignalLines, bool hasClassifier)
{
    private readonly Queue<string> _tail = new(tailLines);
    private readonly List<string> _signal = [];

    public void Add(OutputLine line, LogLevel level)
    {
        if (_tail.Count == tailLines)
        {
            _tail.Dequeue();
        }

        _tail.Enqueue(line.Text);

        var isSignal = hasClassifier ? level >= LogLevel.Error : line.Stream == OutputStream.Stderr;
        if (isSignal && _signal.Count < maxSignalLines && !string.IsNullOrWhiteSpace(line.Text))
        {
            _signal.Add(line.Text);
        }
    }

    public FailureReport ToReport(FailureKind kind, string summary, Exception? exception = null)
    {
        var signal = exception is null ? _signal.ToList() : [$"{exception.GetType().Name}: {exception.Message}"];
        return new FailureReport(kind, summary, signal, _tail.ToList());
    }
}
