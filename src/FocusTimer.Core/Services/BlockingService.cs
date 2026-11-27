using FocusTimer.Core.Models;
using FocusTimer.Core.Policies;
using FocusTimer.Core.Ports;
using FocusTimer.Core.Rules;

namespace FocusTimer.Core.Services;

public sealed class BlockedAppEventArgs : EventArgs
{
    public BlockedAppEventArgs(string processName, string title, BlockAction action)
    {
        ProcessName = processName;
        Title = title;
        Action = action;
    }

    public string ProcessName { get; }
    public string Title { get; }
    public BlockAction Action { get; }
}

public sealed class BlockingService
{
    private static readonly TimeSpan NotificationCooldown = TimeSpan.FromSeconds(5);

    private readonly IAppRuleStore _ruleStore;
    private readonly IWindowController _windowController;
    private readonly INotificationService _notifications;
    private readonly IUsageStore _usageStore;
    private readonly ISessionCoordinator _coordinator;
    private readonly IdlePolicy _idlePolicy;
    private readonly IClock _clock;
    private readonly object _gate = new();
    private IReadOnlyList<AppRule> _rules;
    private readonly Dictionary<string, DateTimeOffset> _lastNotifications = new(StringComparer.OrdinalIgnoreCase);

    public BlockingService(
        IAppRuleStore ruleStore,
        IWindowController windowController,
        INotificationService notifications,
        IUsageStore usageStore,
        ISessionCoordinator coordinator,
        IdlePolicy idlePolicy,
        IClock clock)
    {
        _ruleStore = ruleStore;
        _windowController = windowController;
        _notifications = notifications;
        _usageStore = usageStore;
        _coordinator = coordinator;
        _idlePolicy = idlePolicy;
        _clock = clock;
        _rules = ruleStore.GetAll();
    }

    public event EventHandler<BlockedAppEventArgs>? Blocked;

    public void RefreshRules() => _rules = _ruleStore.GetAll();

    public void Evaluate(ForegroundInfo? foreground)
    {
        if (foreground is null || foreground.IsEmpty || !_idlePolicy.ShouldBlock(_coordinator.State))
        {
            return;
        }

        var rule = DistractionRuleMatcher.Match(_rules, foreground.ProcessName, foreground.Title);
        if (rule is null)
        {
            return;
        }

        if (rule.Action == BlockAction.Minimize)
        {
            _windowController.Minimize(foreground.Handle);
        }
        else
        {
            _windowController.Close(foreground.Handle);
        }

        var sessionId = _coordinator.Current?.Id ?? 0;
        var now = _clock.UtcNow;
        _usageStore.AddBlockEvent(new BlockEvent(0, sessionId, foreground.ProcessName, foreground.Title, now, rule.Action));

        bool notify;
        lock (_gate)
        {
            notify = !_lastNotifications.TryGetValue(foreground.ProcessName, out var last)
                || now - last >= NotificationCooldown;
            if (notify)
            {
                _lastNotifications[foreground.ProcessName] = now;
            }
        }

        if (!notify)
        {
            return;
        }

        _notifications.Play(NotificationKind.Blocked, _coordinator.Settings.SoundEnabled);
        _notifications.Notify("Bloqueo de distracción", $"{foreground.ProcessName} no está permitido durante el enfoque.");
        Blocked?.Invoke(this, new BlockedAppEventArgs(foreground.ProcessName, foreground.Title, rule.Action));
    }
}
