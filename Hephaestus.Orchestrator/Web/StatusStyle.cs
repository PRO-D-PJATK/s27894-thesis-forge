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

    public static string Css(RunStatus status) => $"st-{status.ToString().ToLowerInvariant()}";
    public static string Css(UnitRunStatus status) => $"st-{status.ToString().ToLowerInvariant()}";

    public static string Icon(RunStatus status) => status switch
    {
        RunStatus.Running => Icons.Material.Filled.Autorenew,
        RunStatus.Succeeded => Icons.Material.Filled.CheckCircle,
        _ => Icons.Material.Filled.Cancel
    };

    public static string Icon(UnitRunStatus status) => status switch
    {
        UnitRunStatus.Running => Icons.Material.Filled.Autorenew,
        UnitRunStatus.Succeeded => Icons.Material.Filled.CheckCircle,
        UnitRunStatus.Failed => Icons.Material.Filled.Cancel,
        UnitRunStatus.Cancelled => Icons.Material.Filled.DoNotDisturbOn,
        UnitRunStatus.Skipped => Icons.Material.Filled.RemoveCircleOutline,
        _ => Icons.Material.Outlined.Schedule
    };

    // Stable per-name hue so a unit keeps its colour across the timeline, log tags and reloads.
    // Lightness is left to app.css because it differs between the dark terminal and the light theme.
    public static string UnitHue(string unit)
    {
        if (string.IsNullOrEmpty(unit))
        {
            return "";
        }

        var hash = 2166136261u;
        foreach (var c in unit)
        {
            hash = (hash ^ c) * 16777619u;
        }

        return $"--hue:{hash % 360};--sat:70%";
    }

    public static string Duration(DateTimeOffset? start, DateTimeOffset? end) =>
        start is null ? "" : Format((end ?? DateTimeOffset.UtcNow) - start.Value);

    public static string Format(TimeSpan span) =>
        span.TotalHours >= 1 ? span.ToString(@"h\:mm\:ss")
        : span.TotalMinutes >= 1 ? span.ToString(@"m\:ss")
        : $"{span.TotalSeconds:0.0}s";

    public static string Relative(DateTimeOffset time)
    {
        var ago = DateTimeOffset.UtcNow - time;
        return ago.TotalSeconds < 45 ? "just now"
            : ago.TotalMinutes < 60 ? $"{(int)ago.TotalMinutes}m ago"
            : ago.TotalHours < 24 ? $"{(int)ago.TotalHours}h ago"
            : ago.TotalDays < 30 ? $"{(int)ago.TotalDays}d ago"
            : time.ToLocalTime().ToString("d");
    }

    public static string Absolute(DateTimeOffset time) => time.ToLocalTime().ToString("yyyy-MM-dd HH:mm:ss");
}
