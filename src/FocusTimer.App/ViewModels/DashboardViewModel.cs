using System.Collections.ObjectModel;
using System.Globalization;
using System.IO;
using System.Text;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FocusTimer.Core.Metrics;
using FocusTimer.Core.Rules;
using FocusTimer.Core.Models;
using FocusTimer.Core.Ports;
using FocusTimer.App.Models;

namespace FocusTimer.App.ViewModels;

public sealed partial class DashboardViewModel : ObservableObject
{
    private static readonly IReadOnlyList<string> Palette =
    [
        "#4F7F78", "#5E7391", "#8C8A4E", "#A8626E", "#C46B45", "#6E6A8C", "#7A8F6F", "#9A7B54"
    ];

    private readonly ISessionStore _sessionStore;
    private readonly IUsageStore _usageStore;
    private readonly IAppRuleStore _ruleStore;
    private readonly INotificationService _notifications;
    private readonly Func<string?> _csvPathProvider;

    private IReadOnlyList<UsageInterval> _dayIntervals = [];
    private IReadOnlyList<AppRule> _rules = [];

    [ObservableProperty] private DateTime _selectedDate = DateTime.Today;
    [ObservableProperty] private string _dateLabel = string.Empty;
    [ObservableProperty] private string _monitoredText = "0 m";
    [ObservableProperty] private string _focusText = "0 m";
    [ObservableProperty] private string _breakText = "0 m";
    [ObservableProperty] private string _distractingText = "0 m";
    [ObservableProperty] private int _interceptions;
    [ObservableProperty] private int _completedSessions;
    [ObservableProperty] private bool _hasData;
    [ObservableProperty] private ObservableCollection<AppTimeRow> _topApps = [];
    [ObservableProperty] private IList<RibbonSegment> _segments = new List<RibbonSegment>();
    [ObservableProperty] private IList<double> _markers = new List<double>();
    [ObservableProperty] private ObservableCollection<TrendDay> _trend = [];

    public DashboardViewModel(
        ISessionStore sessionStore,
        IUsageStore usageStore,
        IAppRuleStore ruleStore,
        INotificationService notifications,
        Func<string?> csvPathProvider)
    {
        _sessionStore = sessionStore;
        _usageStore = usageStore;
        _ruleStore = ruleStore;
        _notifications = notifications;
        _csvPathProvider = csvPathProvider;
        Refresh();
    }

    partial void OnSelectedDateChanged(DateTime value) => Refresh();

    [RelayCommand]
    public void Refresh()
    {
        var day = DateOnly.FromDateTime(SelectedDate);
        var (dayStart, dayEnd) = DayBounds(day);
        var (weekStart, _) = DayBounds(day.AddDays(-6));

        var localStart = dayStart.LocalDateTime;
        var localEnd = dayEnd.LocalDateTime;

        var intervals = _usageStore.GetIntervals(weekStart, dayEnd);
        var events = _usageStore.GetBlockEvents(weekStart, dayEnd);
        var sessions = _sessionStore.GetByRange(weekStart, dayEnd);
        _rules = _ruleStore.GetAll();

        var metrics = DailyAggregator.Aggregate(day, intervals, events, sessions, _rules);
        _dayIntervals = intervals
            .Select(i => ClipToDay(i, dayStart, dayEnd))
            .OfType<UsageInterval>()
            .ToList();

        DateLabel = day.ToString("dddd, d 'de' MMMM 'de' yyyy", CultureInfo.GetCultureInfo("es-ES"));
        MonitoredText = FormatDuration(metrics.Monitored);
        FocusText = FormatDuration(metrics.Focus);
        BreakText = FormatDuration(metrics.Break);
        DistractingText = FormatDuration(metrics.Distracting);
        Interceptions = metrics.Interceptions;
        CompletedSessions = metrics.CompletedFocusSessions;
        HasData = metrics.Monitored > TimeSpan.Zero || metrics.Interceptions > 0;

        TopApps = new ObservableCollection<AppTimeRow>(metrics.TopApps.Take(8).Select(a => new AppTimeRow
        {
            ProcessName = a.ProcessName,
            DurationText = FormatDuration(a.Duration),
            PercentText = $"{a.Percent * 100:0}%",
            BarWidth = Math.Clamp(a.Percent * 100, 1, 100)
        }));

        Segments = BuildSegments(intervals, localStart, localEnd);
        Markers = events
            .Where(e => e.OccurredAt.LocalDateTime >= localStart && e.OccurredAt.LocalDateTime < localEnd)
            .Select(e => Position(e.OccurredAt.LocalDateTime, localStart))
            .ToList();

        var trendDays = new List<TrendDay>();
        for (var offset = -6; offset <= 0; offset++)
        {
            var d = day.AddDays(offset);
            var dayMetrics = DailyAggregator.Aggregate(d, intervals, events, sessions, _rules);
            trendDays.Add(new TrendDay
            {
                Label = d.ToString("ddd", CultureInfo.GetCultureInfo("es-ES")).ToUpperInvariant(),
                FocusMinutes = dayMetrics.Focus.TotalMinutes,
                DistractingMinutes = dayMetrics.Distracting.TotalMinutes,
                Tooltip = $"{d:dd/MM}: enfoque {FormatDuration(dayMetrics.Focus)} · distractores {FormatDuration(dayMetrics.Distracting)}"
            });
        }
        Trend = new ObservableCollection<TrendDay>(trendDays);
    }

    [RelayCommand]
    private void ExportCsv()
    {
        if (_dayIntervals.Count == 0)
        {
            _notifications.Notify("Exportar CSV", "No hay intervalos en el día seleccionado.");
            return;
        }

        var path = _csvPathProvider?.Invoke();
        if (string.IsNullOrWhiteSpace(path))
        {
            return;
        }

        var builder = new StringBuilder();
        builder.AppendLine("fecha,fase,proceso,titulo,duracion_segundos,distractora");
        foreach (var interval in _dayIntervals.OrderBy(i => i.StartedAt))
        {
            var duration = (interval.EndedAt ?? DateTimeOffset.UtcNow) - interval.StartedAt;
            var distracting = DistractionRuleMatcher.Match(_rules, interval.ProcessName, interval.WindowTitle) is not null;
            builder.Append(interval.StartedAt.LocalDateTime.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            builder.Append(',');
            builder.Append(interval.Kind == SessionKind.Focus ? "enfoque" : "descanso");
            builder.Append(',');
            builder.Append(Escape(interval.ProcessName));
            builder.Append(',');
            builder.Append(Escape(interval.WindowTitle));
            builder.Append(',');
            builder.Append((int)Math.Max(0, duration.TotalSeconds));
            builder.Append(',');
            builder.AppendLine(distracting ? "si" : "no");
        }

        File.WriteAllText(path, builder.ToString(), new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        _notifications.Notify("CSV exportado", $"{_dayIntervals.Count} intervalos en {Path.GetFileName(path)}");
    }

    private IList<RibbonSegment> BuildSegments(
        IEnumerable<UsageInterval> intervals, DateTime localStart, DateTime localEnd)
    {
        var result = new List<RibbonSegment>();
        foreach (var interval in intervals)
        {
            var start = interval.StartedAt.LocalDateTime;
            var end = (interval.EndedAt ?? localEnd).LocalDateTime;
            if (end <= localStart || start >= localEnd)
            {
                continue;
            }

            start = start < localStart ? localStart : start;
            end = end > localEnd ? localEnd : end;
            var duration = end - start;
            if (duration <= TimeSpan.Zero)
            {
                continue;
            }

            var distracted = DistractionRuleMatcher.Match(_rules, interval.ProcessName, interval.WindowTitle) is not null;
            result.Add(new RibbonSegment
            {
                Start = Position(start, localStart),
                Width = Math.Max(0.002, duration.TotalMinutes / 1440.0),
                ProcessName = interval.ProcessName,
                Color = SegmentColor(interval.ProcessName, distracted),
                Tooltip = $"{interval.ProcessName} · {Trim(interval.WindowTitle, 50)} · {FormatDuration(duration)}"
            });
        }
        return result;
    }

    private static System.Windows.Media.Brush SegmentColor(string process, bool distracted)
    {
        if (distracted)
        {
            return new System.Windows.Media.SolidColorBrush(
                System.Windows.Media.Color.FromArgb(255, 196, 80, 60));
        }

        var hash = process.ToUpperInvariant().Sum(c => c);
        var color = System.Windows.Media.ColorConverter.ConvertFromString(Palette[hash % Palette.Count]);
        return new System.Windows.Media.SolidColorBrush((System.Windows.Media.Color)color);
    }

    private static double Position(DateTime instant, DateTime dayStart) =>
        Math.Clamp((instant - dayStart).TotalMinutes / 1440.0, 0, 1);

    private static UsageInterval? ClipToDay(UsageInterval interval, DateTimeOffset dayStart, DateTimeOffset dayEnd)
    {
        var start = interval.StartedAt < dayStart ? dayStart : interval.StartedAt;
        var end = interval.EndedAt ?? dayEnd;
        if (end > dayEnd)
        {
            end = dayEnd;
        }
        return end <= start ? null : interval with { StartedAt = start, EndedAt = end };
    }

    private static (DateTimeOffset Start, DateTimeOffset End) DayBounds(DateOnly day)
    {
        var startLocal = day.ToDateTime(TimeOnly.MinValue, DateTimeKind.Unspecified);
        var endLocal = startLocal.AddDays(1);
        return (
            new DateTimeOffset(startLocal, TimeZoneInfo.Local.GetUtcOffset(startLocal)),
            new DateTimeOffset(endLocal, TimeZoneInfo.Local.GetUtcOffset(endLocal)));
    }

    private static string FormatDuration(TimeSpan value)
    {
        if (value <= TimeSpan.Zero)
        {
            return "0 m";
        }
        var minutes = (int)Math.Floor(value.TotalMinutes);
        var hours = minutes / 60;
        return hours > 0 ? $"{hours} h {minutes % 60:00} m" : $"{minutes} m";
    }

    private static string Escape(string value) =>
        value.Contains(',') || value.Contains('"') || value.Contains('\n')
            ? "\"" + value.Replace("\"", "\"\"") + "\""
            : value;

    private static string Trim(string text, int max) =>
        string.IsNullOrWhiteSpace(text) ? "Sin título" : text.Length <= max ? text : text[..max] + "…";
}
