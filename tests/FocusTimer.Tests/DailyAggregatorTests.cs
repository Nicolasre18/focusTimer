using FocusTimer.Core.Metrics;
using FocusTimer.Core.Models;

namespace FocusTimer.Tests;

public class DailyAggregatorTests
{
    private static readonly DateTimeOffset Base = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);

    [Fact]
    public void Aggregates_Total_Focus_Break_Distraction_And_Apps()
    {
        var intervals = new[]
        {
            Interval("code.exe", "Program.cs", Base, Base.AddMinutes(60), SessionKind.Focus),
            Interval("chrome.exe", "YouTube", Base.AddMinutes(60), Base.AddMinutes(80), SessionKind.Focus),
            Interval("code.exe", "Program.cs", Base.AddMinutes(80), Base.AddMinutes(110), SessionKind.Break)
        };
        var rules = new[] { new AppRule { ProcessName = "chrome.exe", TitlePattern = "youtube", Enabled = true } };
        var events = new[]
        {
            new BlockEvent(1, 1, "chrome.exe", "YouTube", Base.AddMinutes(65), BlockAction.Minimize)
        };
        var sessions = new[]
        {
            new Session { Kind = SessionKind.Focus, Status = SessionStatus.Completed, EndedAt = Base.AddMinutes(80) }
        };

        var day = DateOnly.FromDateTime(Base.LocalDateTime);
        var metrics = DailyAggregator.Aggregate(day, intervals, events, sessions, rules);

        Assert.Equal(TimeSpan.FromMinutes(110), metrics.Monitored);
        Assert.Equal(TimeSpan.FromMinutes(80), metrics.Focus);
        Assert.Equal(TimeSpan.FromMinutes(30), metrics.Break);
        Assert.Equal(TimeSpan.FromMinutes(20), metrics.Distracting);
        Assert.Equal(1, metrics.Interceptions);
        Assert.Equal(1, metrics.CompletedFocusSessions);
        Assert.Equal("code.exe", metrics.TopApps[0].ProcessName);
        Assert.Equal(90.0 / 110.0, metrics.TopApps[0].Percent, 3);
    }

    [Fact]
    public void Empty_Day_Returns_Zeros()
    {
        var day = DateOnly.FromDateTime(Base.LocalDateTime);
        var metrics = DailyAggregator.Aggregate(day, [], [], [], []);
        Assert.Equal(TimeSpan.Zero, metrics.Monitored);
        Assert.Empty(metrics.TopApps);
    }

    [Fact]
    public void Interval_Crossing_Midnight_Is_Split_Between_Local_Days()
    {
        var midnight = new DateTime(2026, 1, 2, 0, 0, 0, DateTimeKind.Unspecified);
        var boundary = new DateTimeOffset(midnight, TimeZoneInfo.Local.GetUtcOffset(midnight));
        var interval = Interval("code.exe", "Program.cs", boundary.AddMinutes(-20), boundary.AddMinutes(10), SessionKind.Focus);

        var before = DailyAggregator.Aggregate(DateOnly.FromDateTime(boundary.AddMinutes(-1).LocalDateTime), [interval], [], [], []);
        var after = DailyAggregator.Aggregate(DateOnly.FromDateTime(boundary.AddMinutes(1).LocalDateTime), [interval], [], [], []);

        Assert.Equal(TimeSpan.FromMinutes(20), before.Monitored);
        Assert.Equal(TimeSpan.FromMinutes(10), after.Monitored);
    }

    private static UsageInterval Interval(string process, string title, DateTimeOffset start, DateTimeOffset end, SessionKind kind) =>
        new(0, 1, process, title, start, end, kind);
}
