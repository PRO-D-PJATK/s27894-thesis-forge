using Hephaestus.Orchestrator.Logging.Targets.Clickhouse;
using Hephaestus.Orchestrator.Web;

namespace Hephaestus.Core.Tests;

public class LogTailTests
{
    private static readonly DateTime T0 = new(2026, 11, 23, 12, 0, 0, DateTimeKind.Utc);

    private static LogLine Line(int ms, string message) =>
        new(T0.AddMilliseconds(ms), "Information", message, "unit", "stdout", "");

    [Fact]
    public void Skips_lines_returned_again_at_the_cursor()
    {
        var tail = new LogTail();
        tail.Append([Line(0, "a"), Line(1, "b")]);

        var added = tail.Append([Line(1, "b"), Line(2, "c")]);

        Assert.Equal(1, added);
        Assert.Equal(["a", "b", "c"], tail.Lines.Select(l => l.Message));
        Assert.Equal(T0.AddMilliseconds(2), tail.Cursor);
    }

    [Fact]
    public void Keeps_late_rows_in_the_cursor_millisecond()
    {
        var tail = new LogTail();
        tail.Append([Line(1, "b")]);

        var added = tail.Append([Line(1, "b"), Line(1, "late")]);

        Assert.Equal(1, added);
        Assert.Equal(["b", "late"], tail.Lines.Select(l => l.Message));
    }

    [Fact]
    public void Keeps_identical_lines_that_arrive_in_a_later_batch()
    {
        var tail = new LogTail();
        tail.Append([Line(1, "")]);

        var added = tail.Append([Line(1, ""), Line(1, "")]);

        Assert.Equal(1, added);
        Assert.Equal(2, tail.Lines.Count);
    }
}
