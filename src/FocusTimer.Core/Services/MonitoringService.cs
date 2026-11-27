using System.Diagnostics;
using FocusTimer.Core.Models;
using FocusTimer.Core.Policies;
using FocusTimer.Core.Ports;

namespace FocusTimer.Core.Services;

public sealed class MonitoringService
{
    private static readonly TimeSpan FlushInterval = TimeSpan.FromSeconds(15);
    private static readonly long SleepGapMs = 15_000;

    private readonly IClock _clock;
    private readonly IForegroundWindowProbe _foregroundProbe;
    private readonly IIdleProbe _idleProbe;
    private readonly IUsageStore _usageStore;
    private readonly IdlePolicy _idlePolicy;
    private readonly ISessionCoordinator _coordinator;
    private readonly BlockingService _blocking;
    private readonly HashSet<string> _excluded;

    private OpenInterval? _open;
    private long _openIdleId;
    private long _idleSessionId;
    private long _lastTickMs;
    private DateTimeOffset? _lastTickAt;
    private DateTimeOffset _lastFlush;
    private CancellationTokenSource? _cts;

    public MonitoringService(
        IClock clock,
        IForegroundWindowProbe foregroundProbe,
        IIdleProbe idleProbe,
        IUsageStore usageStore,
        IdlePolicy idlePolicy,
        ISessionCoordinator coordinator,
        BlockingService blocking,
        IEnumerable<string>? excludedProcesses = null)
    {
        _clock = clock;
        _foregroundProbe = foregroundProbe;
        _idleProbe = idleProbe;
        _usageStore = usageStore;
        _idlePolicy = idlePolicy;
        _coordinator = coordinator;
        _blocking = blocking;
        var ownProcess = Process.GetCurrentProcess().ProcessName + ".exe";
        _excluded = new HashSet<string>(excludedProcesses ?? [ownProcess], StringComparer.OrdinalIgnoreCase);
        _idleProbe.SessionLocked += OnSessionLocked;
    }

    public ForegroundInfo? LastForeground { get; private set; }

    public async Task RunAsync(CancellationToken cancellationToken)
    {
        _cts = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        using var timer = new PeriodicTimer(TimeSpan.FromSeconds(1));
        try
        {
            while (await timer.WaitForNextTickAsync(_cts.Token))
            {
                ProcessTick();
            }
        }
        catch (OperationCanceledException)
        {
            // Salida normal.
        }
        finally
        {
            CloseAll(_clock.UtcNow);
        }
    }

    public void Stop()
    {
        _cts?.Cancel();
        CloseAll(_clock.UtcNow);
    }

    public void ProcessTick()
    {
        var now = _clock.UtcNow;
        var tick = _clock.TickMs;

        // Un hueco anómalo entre ticks indica suspensión. Se pausa en el último
        // instante observado para que el tiempo dormido no consuma el bloque.
        if (_lastTickMs != 0 && _lastTickAt is not null && tick - _lastTickMs > SleepGapMs)
        {
            var beforeSleep = _lastTickAt.Value;
            CloseAll(beforeSleep);
            _coordinator.Pause(beforeSleep);
            LastForeground = null;
        }
        _lastTickMs = tick;
        _lastTickAt = now;

        _coordinator.CompleteIfDue();

        var state = _coordinator.State;
        if (!_idlePolicy.ShouldTrack(state))
        {
            CloseAll(now);
            LastForeground = null;
            return;
        }

        if (_idlePolicy.IsIdle(_idleProbe.IdleTime))
        {
            _coordinator.Pause();
            CloseInterval(now);
            OpenIdle(now, _coordinator.Current?.Id ?? 0);
            LastForeground = null;
            return;
        }

        CloseIdle(now);

        var foreground = _foregroundProbe.GetForeground();
        if (foreground is null || foreground.IsEmpty || IsExcluded(foreground.ProcessName))
        {
            CloseInterval(now);
            LastForeground = null;
            return;
        }

        LastForeground = foreground;
        var sessionId = _coordinator.Current?.Id ?? 0;
        var kind = state == Models.SessionState.FocusRunning ? SessionKind.Focus : SessionKind.Break;

        if (_open is not null
            && (_open.SessionId != sessionId
                || _open.Kind != kind
                || !_open.Process.Equals(foreground.ProcessName, StringComparison.OrdinalIgnoreCase)
                || !_open.Title.Equals(foreground.Title, StringComparison.Ordinal)))
        {
            CloseInterval(now);
        }

        if (_open is null)
        {
            var id = _usageStore.AddInterval(new UsageInterval(
                0, sessionId, foreground.ProcessName, foreground.Title, now, now, kind));
            _open = new OpenInterval
            {
                Id = id,
                SessionId = sessionId,
                Process = foreground.ProcessName,
                Title = foreground.Title,
                Kind = kind
            };
        }
        else
        {
            _usageStore.UpdateIntervalEnd(_open.Id, now);
        }

        _blocking.Evaluate(foreground);

        if (now - _lastFlush >= FlushInterval)
        {
            _lastFlush = now;
            _coordinator.UpdateHeartbeat();
        }
    }

    private void OnSessionLocked(object? sender, EventArgs e)
    {
        var now = _clock.UtcNow;
        CloseAll(now);
        _coordinator.Pause(now);
        LastForeground = null;
    }

    private bool IsExcluded(string processName) =>
        _excluded.Contains(processName.EndsWith(".exe", StringComparison.OrdinalIgnoreCase)
            ? processName
            : processName + ".exe");

    private void OpenIdle(DateTimeOffset now, long sessionId)
    {
        if (_openIdleId != 0)
        {
            return;
        }
        _idleSessionId = sessionId;
        _openIdleId = _usageStore.AddIdlePeriod(new IdlePeriod(0, sessionId, now, now));
    }

    private void CloseIdle(DateTimeOffset now)
    {
        if (_openIdleId == 0)
        {
            return;
        }
        _usageStore.UpdateIdleEnd(_openIdleId, now);
        _openIdleId = 0;
        _idleSessionId = 0;
    }

    private void CloseInterval(DateTimeOffset now)
    {
        if (_open is null)
        {
            return;
        }
        _usageStore.UpdateIntervalEnd(_open.Id, now);
        _open = null;
    }

    private void CloseAll(DateTimeOffset now)
    {
        CloseInterval(now);
        CloseIdle(now);
    }

    private sealed class OpenInterval
    {
        public long Id { get; init; }
        public long SessionId { get; init; }
        public string Process { get; init; } = string.Empty;
        public string Title { get; init; } = string.Empty;
        public SessionKind Kind { get; init; }
    }
}
