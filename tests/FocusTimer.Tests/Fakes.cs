using FocusTimer.Core.Models;
using FocusTimer.Core.Options;
using FocusTimer.Core.Ports;

namespace FocusTimer.Tests;

internal sealed class FakeClock : IClock
{
    public DateTimeOffset UtcNow { get; set; } = new(2026, 1, 1, 10, 0, 0, TimeSpan.Zero);
    public long TickMs { get; set; } = 10_000;

    public void Advance(TimeSpan duration)
    {
        UtcNow += duration;
        TickMs += (long)duration.TotalMilliseconds;
    }
}

internal sealed class FakeForegroundProbe : IForegroundWindowProbe
{
    public ForegroundInfo? Value { get; set; }
    public ForegroundInfo? GetForeground() => Value;
}

internal sealed class FakeIdleProbe : IIdleProbe
{
    public TimeSpan Idle { get; set; }
    public TimeSpan IdleTime => Idle;
    public event EventHandler? SessionLocked;
    public void Lock() => SessionLocked?.Invoke(this, EventArgs.Empty);
}

internal sealed class FakeWindowController : IWindowController
{
    public List<IntPtr> Minimized { get; } = [];
    public List<IntPtr> Closed { get; } = [];
    public void Minimize(IntPtr handle) => Minimized.Add(handle);
    public void Close(IntPtr handle) => Closed.Add(handle);
}

internal sealed class FakeNotifications : INotificationService
{
    public List<string> Notifications { get; } = [];
    public List<NotificationKind> Sounds { get; } = [];
    public string? TrayText { get; private set; }
    public void Notify(string title, string message) => Notifications.Add($"{title}: {message}");
    public void Play(NotificationKind kind, bool enabled)
    {
        if (enabled) Sounds.Add(kind);
    }
    public void SetTrayText(string text, TimeSpan? remaining) => TrayText = text;
}

internal sealed class InMemorySessionStore : ISessionStore
{
    public List<Session> Items { get; } = [];
    public long Add(Session session)
    {
        session.Id = Items.Count + 1;
        Items.Add(session);
        return session.Id;
    }
    public void Update(Session session) { }
    public IReadOnlyList<Session> GetAll() => Items.ToList();
    public IReadOnlyList<Session> GetByRange(DateTimeOffset fromUtc, DateTimeOffset toUtc) => Items.ToList();
}

internal sealed class InMemoryUsageStore : IUsageStore
{
    public List<UsageInterval> Intervals { get; } = [];
    public List<IdlePeriod> IdlePeriods { get; } = [];
    public List<BlockEvent> BlockEvents { get; } = [];

    public long AddInterval(UsageInterval interval)
    {
        var stored = interval with { Id = Intervals.Count + 1 };
        Intervals.Add(stored);
        return stored.Id;
    }

    public void UpdateIntervalEnd(long id, DateTimeOffset endedAt)
    {
        var index = Intervals.FindIndex(i => i.Id == id);
        if (index >= 0) Intervals[index] = Intervals[index] with { EndedAt = endedAt };
    }

    public long AddIdlePeriod(IdlePeriod period)
    {
        var stored = period with { Id = IdlePeriods.Count + 1 };
        IdlePeriods.Add(stored);
        return stored.Id;
    }

    public void UpdateIdleEnd(long id, DateTimeOffset endedAt)
    {
        var index = IdlePeriods.FindIndex(i => i.Id == id);
        if (index >= 0) IdlePeriods[index] = IdlePeriods[index] with { EndedAt = endedAt };
    }

    public void AddBlockEvent(BlockEvent blockEvent) => BlockEvents.Add(blockEvent);

    public void CloseOpenRecords(DateTimeOffset end)
    {
        for (var i = 0; i < Intervals.Count; i++)
            if (Intervals[i].EndedAt is null) Intervals[i] = Intervals[i] with { EndedAt = end };
        for (var i = 0; i < IdlePeriods.Count; i++)
            if (IdlePeriods[i].EndedAt is null) IdlePeriods[i] = IdlePeriods[i] with { EndedAt = end };
    }

    public IReadOnlyList<UsageInterval> GetIntervals(DateTimeOffset fromUtc, DateTimeOffset toUtc) => Intervals.ToList();
    public IReadOnlyList<BlockEvent> GetBlockEvents(DateTimeOffset fromUtc, DateTimeOffset toUtc) => BlockEvents.ToList();
}

internal sealed class InMemorySettingsStore : ISettingsStore
{
    public AppSettings Value { get; set; } = new();
    public string DatabasePath => "memory";
    public AppSettings Load() => Value.Clone();
    public void Save(AppSettings settings) => Value = settings.Clone();
    public void ClearHistory() { }
}

internal sealed class InMemoryRuleStore : IAppRuleStore
{
    public List<AppRule> Rules { get; } = [];
    public IReadOnlyList<AppRule> GetAll() => Rules.ToList();
    public long Add(AppRule rule)
    {
        rule.Id = Rules.Count + 1;
        Rules.Add(rule);
        return rule.Id;
    }
    public void Update(AppRule rule) { }
    public void Delete(long id) => Rules.RemoveAll(r => r.Id == id);
}
