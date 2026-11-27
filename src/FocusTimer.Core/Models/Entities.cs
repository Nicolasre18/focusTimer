namespace FocusTimer.Core.Models;

public enum SessionKind
{
    Focus,
    Break
}

public enum SessionStatus
{
    Running,
    Paused,
    Completed,
    Interrupted,
    Stopped
}

public enum SessionState
{
    Idle,
    FocusRunning,
    FocusPaused,
    BreakRunning,
    BreakPaused
}

public enum BlockAction
{
    Minimize,
    Close
}

public enum NotificationKind
{
    FocusEnded,
    BreakEnded,
    Blocked
}

public sealed class Session
{
    public long Id { get; set; }
    public SessionKind Kind { get; set; }
    public DateTimeOffset StartedAt { get; set; }
    public DateTimeOffset? EndedAt { get; set; }
    public int PlannedSeconds { get; set; }
    public int PausedSeconds { get; set; }
    public SessionStatus Status { get; set; } = SessionStatus.Running;
    public DateTimeOffset LastHeartbeatAt { get; set; }

    public bool IsActive => Status is SessionStatus.Running or SessionStatus.Paused;
}

public sealed class AppRule
{
    public long Id { get; set; }
    public string ProcessName { get; set; } = string.Empty;
    public string? TitlePattern { get; set; }
    public BlockAction Action { get; set; } = BlockAction.Minimize;
    public bool Enabled { get; set; } = true;
    public DateTimeOffset CreatedAt { get; set; }
}

public sealed record UsageInterval(
    long Id,
    long SessionId,
    string ProcessName,
    string WindowTitle,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt,
    SessionKind Kind);

public sealed record IdlePeriod(
    long Id,
    long SessionId,
    DateTimeOffset StartedAt,
    DateTimeOffset? EndedAt);

public sealed record BlockEvent(
    long Id,
    long SessionId,
    string ProcessName,
    string WindowTitle,
    DateTimeOffset OccurredAt,
    BlockAction Action);

public sealed record ForegroundInfo(IntPtr Handle, string ProcessName, string Title)
{
    public bool IsEmpty => Handle == IntPtr.Zero || string.IsNullOrWhiteSpace(ProcessName);
}

public sealed record Hotkey(string Key, bool Ctrl = true, bool Alt = true, bool Shift = false);

public sealed record AppTime(string ProcessName, TimeSpan Duration, double Percent);

public sealed record DayMetrics(
    DateOnly Day,
    TimeSpan Monitored,
    TimeSpan Focus,
    TimeSpan Break,
    TimeSpan Distracting,
    int Interceptions,
    int CompletedFocusSessions,
    IReadOnlyList<AppTime> TopApps);
