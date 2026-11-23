using Hephaestus.Orchestrator.Persistence;
using MudBlazor;

namespace Hephaestus.Orchestrator.Web;

public static class StatusStyle
{
    public static Color Of(RunStatus status) => status switch
    {
        RunStatus.Running => Color.Info,
        RunStatus.Succeeded => Color.Success,
        _ => Color.Error
    };

    public static Color Of(UnitRunStatus status) => status switch
    {
        UnitRunStatus.Running => Color.Info,
        UnitRunStatus.Succeeded => Color.Success,
        UnitRunStatus.Failed => Color.Error,
        UnitRunStatus.Cancelled => Color.Warning,
        _ => Color.Default
    };

    public static string Duration(DateTimeOffset? start, DateTimeOffset? end)
    {
        if (start is null)
        {
            return "";
        }

        var span = (end ?? DateTimeOffset.UtcNow) - start.Value;
        return span.TotalHours >= 1 ? span.ToString(@"h\:mm\:ss")
            : span.TotalMinutes >= 1 ? span.ToString(@"m\:ss")
            : $"{span.TotalSeconds:0.0}s";
    }
}
