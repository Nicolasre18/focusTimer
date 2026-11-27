using FocusTimer.Core.Models;

namespace FocusTimer.Core.State;

/// <summary>
/// Pure state machine for a single focus/break block. Time calculations use UTC
/// wall-clock instants supplied by <see cref="IClock"/> so they survive sleep.
/// </summary>
public sealed class SessionStateMachine
{
    private DateTimeOffset? _pausedAt;

    public Session? Current { get; private set; }

    public SessionState State => Current switch
    {
        null => SessionState.Idle,
        { Status: SessionStatus.Running, Kind: SessionKind.Focus } => SessionState.FocusRunning,
        { Status: SessionStatus.Paused, Kind: SessionKind.Focus } => SessionState.FocusPaused,
        { Status: SessionStatus.Running, Kind: SessionKind.Break } => SessionState.BreakRunning,
        { Status: SessionStatus.Paused, Kind: SessionKind.Break } => SessionState.BreakPaused,
        _ => SessionState.Idle
    };

    public bool IsTracking => State is SessionState.FocusRunning or SessionState.BreakRunning;

    public bool IsBlocking => State == SessionState.FocusRunning;

    public bool Start(SessionKind kind, DateTimeOffset now, TimeSpan planned, out Session session)
    {
        if (Current is { IsActive: true })
        {
            session = null!;
            return false;
        }

        session = new Session
        {
            Kind = kind,
            StartedAt = now,
            PlannedSeconds = (int)Math.Round(planned.TotalSeconds),
            Status = SessionStatus.Running,
            LastHeartbeatAt = now
        };
        Current = session;
        _pausedAt = null;
        return true;
    }

    public bool Pause(DateTimeOffset now)
    {
        if (Current is not { Status: SessionStatus.Running })
        {
            return false;
        }

        Current.Status = SessionStatus.Paused;
        _pausedAt = now;
        Current.LastHeartbeatAt = now;
        return true;
    }

    public bool Resume(DateTimeOffset now)
    {
        if (Current is not { Status: SessionStatus.Paused } || _pausedAt is null)
        {
            return false;
        }

        var paused = now - _pausedAt.Value;
        if (paused > TimeSpan.Zero)
        {
            Current.PausedSeconds += (int)Math.Round(paused.TotalSeconds);
        }

        _pausedAt = null;
        Current.Status = SessionStatus.Running;
        Current.LastHeartbeatAt = now;
        return true;
    }

    public Session? Complete(DateTimeOffset now)
    {
        if (Current is not { Status: SessionStatus.Running })
        {
            return null;
        }

        if (Remaining(now) > TimeSpan.Zero)
        {
            return null;
        }

        Current.Status = SessionStatus.Completed;
        Current.EndedAt = now;
        Current.LastHeartbeatAt = now;
        var completed = Current;
        Current = null;
        _pausedAt = null;
        return completed;
    }

    public Session? Stop(DateTimeOffset now)
    {
        if (Current is null or { IsActive: false })
        {
            return null;
        }

        Current.Status = SessionStatus.Stopped;
        Current.EndedAt = now;
        Current.LastHeartbeatAt = now;
        var stopped = Current;
        Current = null;
        _pausedAt = null;
        return stopped;
    }

    public TimeSpan Remaining(DateTimeOffset now)
    {
        if (Current is null)
        {
            return TimeSpan.Zero;
        }

        var elapsed = now - Current.StartedAt - TimeSpan.FromSeconds(Current.PausedSeconds);
        if (_pausedAt is not null)
        {
            elapsed -= now - _pausedAt.Value;
        }

        var remaining = TimeSpan.FromSeconds(Current.PlannedSeconds) - elapsed;
        return remaining > TimeSpan.Zero ? remaining : TimeSpan.Zero;
    }

    public void Restore(Session session)
    {
        Current = session;
        _pausedAt = session.Status == SessionStatus.Paused ? session.LastHeartbeatAt : null;
    }
}
