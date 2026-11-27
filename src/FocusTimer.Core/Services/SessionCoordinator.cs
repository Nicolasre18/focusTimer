using FocusTimer.Core.Models;
using FocusTimer.Core.Options;
using FocusTimer.Core.Ports;
using FocusTimer.Core.State;

namespace FocusTimer.Core.Services;

public sealed class SessionCoordinator : ISessionCoordinator
{
    private readonly object _gate = new();
    private readonly SessionStateMachine _machine = new();
    private readonly ISettingsStore _settingsStore;
    private readonly ISessionStore _sessionStore;
    private readonly IUsageStore _usageStore;
    private readonly IClock _clock;
    private readonly INotificationService _notifications;

    public SessionCoordinator(
        ISettingsStore settingsStore,
        ISessionStore sessionStore,
        IUsageStore usageStore,
        IClock clock,
        INotificationService notifications)
    {
        _settingsStore = settingsStore;
        _sessionStore = sessionStore;
        _usageStore = usageStore;
        _clock = clock;
        _notifications = notifications;
        Settings = _settingsStore.Load();
    }

    public event EventHandler? StateChanged;

    public AppSettings Settings { get; private set; }

    public SessionState State
    {
        get { lock (_gate) return _machine.State; }
    }

    public Session? Current
    {
        get { lock (_gate) return _machine.Current; }
    }

    public TimeSpan Remaining
    {
        get { lock (_gate) return _machine.Remaining(_clock.UtcNow); }
    }

    public bool StartFocus() => Start(SessionKind.Focus, Settings.FocusMinutes);

    public bool StartBreak() => Start(SessionKind.Break, Settings.BreakMinutes);

    public bool Pause() => Pause(_clock.UtcNow);

    public bool Pause(DateTimeOffset at)
    {
        bool changed;
        lock (_gate)
        {
            changed = _machine.Pause(at);
            if (changed && _machine.Current is not null)
            {
                _sessionStore.Update(_machine.Current);
            }
        }
        if (changed) OnChanged();
        return changed;
    }

    public bool Resume()
    {
        bool changed;
        lock (_gate)
        {
            changed = _machine.Resume(_clock.UtcNow);
            if (changed && _machine.Current is not null)
            {
                _sessionStore.Update(_machine.Current);
            }
        }
        if (changed) OnChanged();
        return changed;
    }

    public bool Stop()
    {
        Session? stopped;
        lock (_gate)
        {
            stopped = _machine.Stop(_clock.UtcNow);
            if (stopped is not null)
            {
                _sessionStore.Update(stopped);
            }
        }
        if (stopped is not null) OnChanged();
        return stopped is not null;
    }

    public Session? CompleteIfDue()
    {
        Session? completed;
        lock (_gate)
        {
            completed = _machine.Complete(_clock.UtcNow);
            if (completed is not null)
            {
                _sessionStore.Update(completed);
                var title = completed.Kind == SessionKind.Focus ? "Enfoque completado" : "Descanso terminado";
                var message = completed.Kind == SessionKind.Focus
                    ? "Buen trabajo. Toma un descanso cuando quieras."
                    : "Vuelve al enfoque cuando estés listo.";
                _notifications.Notify(title, message);
                _notifications.Play(
                    completed.Kind == SessionKind.Focus ? NotificationKind.FocusEnded : NotificationKind.BreakEnded,
                    Settings.SoundEnabled);
            }
        }

        if (completed is null)
        {
            return null;
        }

        OnChanged();
        if (Settings.AutoStartBreak && completed.Kind == SessionKind.Focus)
        {
            StartBreak();
        }
        return completed;
    }

    public void Recover()
    {
        lock (_gate)
        {
            foreach (var session in _sessionStore.GetAll())
            {
                if (session.EndedAt is not null || !session.IsActive)
                {
                    continue;
                }
                session.Status = SessionStatus.Interrupted;
                session.EndedAt = session.LastHeartbeatAt;
                _sessionStore.Update(session);
            }
            _usageStore.CloseOpenRecords(_clock.UtcNow);
        }
        OnChanged();
    }

    public void UpdateHeartbeat()
    {
        lock (_gate)
        {
            if (_machine.Current is not { Status: SessionStatus.Running })
            {
                return;
            }
            _machine.Current.LastHeartbeatAt = _clock.UtcNow;
            _sessionStore.Update(_machine.Current);
        }
    }

    public void ReloadSettings() => Settings = _settingsStore.Load();

    public void RefreshTray()
    {
        var state = State;
        var label = state switch
        {
            SessionState.FocusRunning => "Enfoque",
            SessionState.FocusPaused => "Enfoque en pausa",
            SessionState.BreakRunning => "Descanso",
            SessionState.BreakPaused => "Descanso en pausa",
            _ => "Focus Timer"
        };
        _notifications.SetTrayText(label, state is SessionState.FocusRunning or SessionState.BreakRunning ? Remaining : null);
    }

    private bool Start(SessionKind kind, int minutes)
    {
        bool started;
        lock (_gate)
        {
            started = _machine.Start(kind, _clock.UtcNow, TimeSpan.FromMinutes(minutes), out var session);
            if (started)
            {
                session.Id = _sessionStore.Add(session);
            }
        }
        if (started) OnChanged();
        return started;
    }

    private void OnChanged()
    {
        RefreshTray();
        StateChanged?.Invoke(this, EventArgs.Empty);
    }
}
