using FocusTimer.Core.Models;
using FocusTimer.Core.Options;

namespace FocusTimer.Core.Ports;

public interface IClock
{
    DateTimeOffset UtcNow { get; }
    long TickMs { get; }
}

public interface IForegroundWindowProbe
{
    ForegroundInfo? GetForeground();
}

public interface IIdleProbe
{
    TimeSpan IdleTime { get; }
    event EventHandler? SessionLocked;
}

public interface IWindowController
{
    void Minimize(IntPtr handle);
    void Close(IntPtr handle);
}

public interface INotificationService
{
    void Notify(string title, string message);
    void Play(NotificationKind kind, bool enabled);
    void SetTrayText(string text, TimeSpan? remaining);
}

public interface IAutoStart
{
    bool IsEnabled { get; set; }
}

public interface IGlobalHotkey
{
    bool Register(Hotkey hotkey, Action callback);
    void Unregister();
}

public interface ISettingsStore
{
    AppSettings Load();
    void Save(AppSettings settings);
    string DatabasePath { get; }
    void ClearHistory();
}

public interface ISessionStore
{
    long Add(Session session);
    void Update(Session session);
    IReadOnlyList<Session> GetAll();
    IReadOnlyList<Session> GetByRange(DateTimeOffset fromUtc, DateTimeOffset toUtc);
}

public interface ISessionCoordinator
{
    SessionState State { get; }
    Session? Current { get; }
    TimeSpan Remaining { get; }
    AppSettings Settings { get; }
    bool StartFocus();
    bool StartBreak();
    bool Pause();
    bool Pause(DateTimeOffset at);
    bool Resume();
    bool Stop();
    Session? CompleteIfDue();
    void Recover();
    void UpdateHeartbeat();
    void RefreshTray();
    event EventHandler? StateChanged;
}

public interface IUsageStore
{
    long AddInterval(UsageInterval interval);
    void UpdateIntervalEnd(long id, DateTimeOffset endedAt);
    long AddIdlePeriod(IdlePeriod period);
    void UpdateIdleEnd(long id, DateTimeOffset endedAt);
    void AddBlockEvent(BlockEvent blockEvent);
    void CloseOpenRecords(DateTimeOffset end);
    IReadOnlyList<UsageInterval> GetIntervals(DateTimeOffset fromUtc, DateTimeOffset toUtc);
    IReadOnlyList<BlockEvent> GetBlockEvents(DateTimeOffset fromUtc, DateTimeOffset toUtc);
}

public interface IAppRuleStore
{
    IReadOnlyList<AppRule> GetAll();
    long Add(AppRule rule);
    void Update(AppRule rule);
    void Delete(long id);
}
