using System.Windows.Media;
using Brush = System.Windows.Media.Brush;
using Brushes = System.Windows.Media.Brushes;

namespace FocusTimer.App.Models;

public sealed class RibbonSegment
{
    public double Start { get; init; }
    public double Width { get; init; }
    public string ProcessName { get; init; } = string.Empty;
    public Brush Color { get; init; } = Brushes.Gray;
    public string Tooltip { get; init; } = string.Empty;
}

public sealed class TrendDay
{
    public string Label { get; init; } = string.Empty;
    public double FocusMinutes { get; init; }
    public double DistractingMinutes { get; init; }
    public string Tooltip { get; init; } = string.Empty;
}

public sealed class AppTimeRow
{
    public string ProcessName { get; init; } = string.Empty;
    public string DurationText { get; init; } = string.Empty;
    public string PercentText { get; init; } = string.Empty;
    public double BarWidth { get; init; }
}

public sealed class RuleRow
{
    public long Id { get; init; }
    public string ProcessName { get; init; } = string.Empty;
    public string? TitlePattern { get; init; }
    public string ActionText { get; init; } = string.Empty;
    public bool Enabled { get; init; }
    public string EnabledText => Enabled ? "Activa" : "Inactiva";
}

public sealed record NavigationItem(string Key, string Glyph, string Title, object ViewModel);
