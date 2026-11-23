using Hephaestus.Orchestrator.Logging.Targets.Clickhouse;

namespace Hephaestus.Orchestrator.Web;

// Follows a run's logs by polling with `timestamp >= Cursor`. A later batch can still bring rows in the
// cursor's millisecond, so we remember how many of each line we already have there and skip only those.
public sealed class LogTail
{
    private readonly List<LogLine> _lines = [];
    private Dictionary<LogLine, int> _atCursor = [];

    public DateTime Cursor { get; private set; } = DateTime.UnixEpoch;
    public IReadOnlyList<LogLine> Lines => _lines;

    public int Append(IReadOnlyList<LogLine> batch)
    {
        var alreadySeen = new Dictionary<LogLine, int>(_atCursor);
        var added = 0;
        foreach (var line in batch)
        {
            if (line.Timestamp == Cursor && alreadySeen.GetValueOrDefault(line) is > 0 and var seen)
            {
                alreadySeen[line] = seen - 1;
                continue;
            }

            if (line.Timestamp != Cursor)
            {
                Cursor = line.Timestamp;
                _atCursor = [];
            }

            _atCursor[line] = _atCursor.GetValueOrDefault(line) + 1;
            _lines.Add(line);
            added++;
        }

        return added;
    }
}
