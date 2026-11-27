using System.Drawing;
using System.Media;
using System.Windows.Forms;
using FocusTimer.Core.Models;
using FocusTimer.Core.Ports;

namespace FocusTimer.Infrastructure.Adapters;

public sealed class TrayNotificationService : INotificationService, IDisposable
{
    private readonly SynchronizationContext? _uiContext;
    private readonly NotifyIcon _icon;

    public TrayNotificationService(SynchronizationContext? context = null)
    {
        _uiContext = context ?? SynchronizationContext.Current;
        _icon = new NotifyIcon
        {
            Icon = SystemIcons.Application,
            Text = "Focus Timer",
            Visible = true
        };
        _icon.DoubleClick += (_, _) => TrayDoubleClick?.Invoke(this, EventArgs.Empty);
    }

    public event EventHandler? TrayDoubleClick;

    public void SetMenu(ContextMenuStrip menu) => OnUi(() => _icon.ContextMenuStrip = menu);

    public void Notify(string title, string message) =>
        OnUi(() => _icon.ShowBalloonTip(4000, title, message, ToolTipIcon.Info));

    public void Play(NotificationKind kind, bool enabled)
    {
        if (!enabled)
        {
            return;
        }

        switch (kind)
        {
            case NotificationKind.FocusEnded:
                SystemSounds.Asterisk.Play();
                break;
            case NotificationKind.BreakEnded:
                SystemSounds.Beep.Play();
                break;
            case NotificationKind.Blocked:
                SystemSounds.Exclamation.Play();
                break;
        }
    }

    public void SetTrayText(string text, TimeSpan? remaining)
    {
        var value = remaining is null
            ? text
            : $"{text} · {FormatDuration(remaining.Value)}";
        if (value.Length > 63)
        {
            value = value[..63];
        }
        OnUi(() => _icon.Text = value);
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }

    private void OnUi(Action action)
    {
        if (_uiContext is null)
        {
            action();
        }
        else
        {
            _uiContext.Post(_ => action(), null);
        }
    }

    private static string FormatDuration(TimeSpan remaining) =>
        $"{(int)Math.Floor(remaining.TotalMinutes):00}:{remaining.Seconds:00}";
}
