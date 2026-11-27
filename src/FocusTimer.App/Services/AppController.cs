using System.ComponentModel;
using System.IO;
using System.IO.Pipes;
using Microsoft.Extensions.DependencyInjection;
using FocusTimer.Core.Models;
using FocusTimer.Core.Options;
using FocusTimer.Core.Ports;
using FocusTimer.Core.Policies;
using FocusTimer.Core.Services;
using FocusTimer.App.ViewModels;
using FocusTimer.App.Views;
using FocusTimer.Infrastructure.Adapters;

namespace FocusTimer.App.Services;

/// <summary>
/// Owns the desktop plumbing: tray menu, global hotkey, monitoring loop,
/// single-instance pipe and the blocking overlay. All UI access is marshalled
/// to the WPF dispatcher because the monitoring loop runs on a worker task.
/// </summary>
public sealed class AppController : IDisposable
{
    private const string PipeName = "FocusTimer.Ipc";

    private readonly IServiceProvider _services;
    private readonly ISessionCoordinator _coordinator;
    private readonly IGlobalHotkey _hotkey;
    private readonly TrayNotificationService _tray;
    private readonly IdlePolicy _idlePolicy;
    private readonly ISettingsStore _settingsStore;
    private readonly BlockingService _blocking;
    private readonly MonitoringService _monitoring;
    private readonly MainViewModel _mainViewModel;

    private MainWindow? _window;
    private BlockOverlayWindow? _overlay;
    private CancellationTokenSource? _cts;
    private Task? _monitorTask;
    private Task? _pipeTask;
    private System.Windows.Forms.ContextMenuStrip? _menu;
    private bool _disposed;

    public AppController(
        IServiceProvider services,
        ISessionCoordinator coordinator,
        IGlobalHotkey hotkey,
        TrayNotificationService tray,
        IdlePolicy idlePolicy,
        ISettingsStore settingsStore,
        BlockingService blocking,
        MonitoringService monitoring,
        MainViewModel mainViewModel)
    {
        _services = services;
        _coordinator = coordinator;
        _hotkey = hotkey;
        _tray = tray;
        _idlePolicy = idlePolicy;
        _settingsStore = settingsStore;
        _blocking = blocking;
        _monitoring = monitoring;
        _mainViewModel = mainViewModel;
    }

    public void Start()
    {
        _coordinator.Recover();
        var settings = _settingsStore.Load();
        _idlePolicy.Threshold = TimeSpan.FromMinutes(settings.IdleMinutes);

        _window = _services.GetRequiredService<MainWindow>();
        _window.Closing += OnWindowClosing;
        _window.Show();

        _menu = new System.Windows.Forms.ContextMenuStrip();
        _menu.Opening += (_, _) => BuildMenu();
        _tray.SetMenu(_menu);
        _tray.TrayDoubleClick += OnTrayDoubleClick;
        _blocking.Blocked += OnBlocked;

        RegisterHotkey(settings.Hotkey);

        _cts = new CancellationTokenSource();
        _monitorTask = _monitoring.RunAsync(_cts.Token);
        _pipeTask = ListenForSecondInstanceAsync(_cts.Token);
        _coordinator.RefreshTray();
    }

    public void RegisterHotkey(Hotkey hotkey)
    {
        _hotkey.Unregister();
        if (!_hotkey.Register(hotkey, ToggleFocus))
        {
            _tray.Notify("Atajo no disponible", "Otra app usa Ctrl+Alt+" + hotkey.Key + ".");
        }
    }

    public void Show()
    {
        RunOnUi(() =>
        {
            _window ??= _services.GetRequiredService<MainWindow>();
            if (!_window.IsVisible)
            {
                _window.Show();
            }
            _window.WindowState = System.Windows.WindowState.Normal;
            _window.Activate();
            _window.Focus();
        });
    }

    public void ShowPanel()
    {
        RunOnUi(() =>
        {
            Show();
            _mainViewModel.NavigateTo("Panel");
            if (_window is not null && _mainViewModel.SelectedItem is not null)
            {
                _window.Title = "Focus Timer · Panel";
            }
        });
    }

    public void ToggleFocus()
    {
        RunOnUi(() =>
        {
            switch (_coordinator.State)
            {
                case SessionState.Idle:
                    _coordinator.StartFocus();
                    break;
                case SessionState.FocusRunning:
                    _coordinator.Pause();
                    break;
                case SessionState.FocusPaused:
                    _coordinator.Resume();
                    break;
            }
        });
    }

    public void Exit()
    {
        RunOnUi(() => System.Windows.Application.Current.Shutdown());
    }

    public void Dispose()
    {
        if (_disposed)
        {
            return;
        }
        _disposed = true;

        _cts?.Cancel();
        _monitoring.Stop();
        _hotkey.Unregister();
        _blocking.Blocked -= OnBlocked;
        _tray.TrayDoubleClick -= OnTrayDoubleClick;

        try
        {
            _monitorTask?.Wait(TimeSpan.FromSeconds(2));
        }
        catch (AggregateException)
        {
            // El bucle ya cerró los registros abiertos en su bloque finally.
        }

        _menu?.Dispose();
        _tray.Dispose();
        (_services as IDisposable)?.Dispose();
    }

    private void OnWindowClosing(object? sender, CancelEventArgs e)
    {
        e.Cancel = true;
        _window?.Hide();
    }

    private void OnTrayDoubleClick(object? sender, EventArgs e) => Show();

    private void BuildMenu()
    {
        if (_menu is null)
        {
            return;
        }
        _menu.Items.Clear();

        _menu.Items.Add(new System.Windows.Forms.ToolStripMenuItem(
            _window is { IsVisible: true } ? "Ocultar ventana" : "Mostrar ventana",
            null, (_, _) => RunOnUi(() =>
            {
                if (_window is null) return;
                if (_window.IsVisible) _window.Hide(); else Show();
            })));

        var state = _coordinator.State;
        var toggleLabel = state switch
        {
            SessionState.Idle => "Iniciar enfoque",
            SessionState.FocusPaused => "Reanudar enfoque",
            SessionState.FocusRunning => "Pausar enfoque",
            _ => "En descanso"
        };
        _menu.Items.Add(new System.Windows.Forms.ToolStripMenuItem(toggleLabel, null, (_, _) => ToggleFocus())
        {
            Enabled = state is SessionState.Idle or SessionState.FocusRunning or SessionState.FocusPaused
        });

        _menu.Items.Add(new System.Windows.Forms.ToolStripMenuItem(
            "Iniciar descanso", null, (_, _) => RunOnUi(() => _coordinator.StartBreak())));
        _menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        _menu.Items.Add(new System.Windows.Forms.ToolStripMenuItem(
            "Abrir panel", null, (_, _) => ShowPanel()));
        _menu.Items.Add(new System.Windows.Forms.ToolStripSeparator());
        _menu.Items.Add(new System.Windows.Forms.ToolStripMenuItem("Salir", null, (_, _) => Exit()));
    }

    private void OnBlocked(object? sender, BlockedAppEventArgs e)
    {
        RunOnUi(() =>
        {
            _overlay ??= _services.GetRequiredService<BlockOverlayWindow>();
            _overlay.ShowBlocked(e.ProcessName, e.Title, e.Action);
        });
    }

    private async Task ListenForSecondInstanceAsync(CancellationToken token)
    {
        while (!token.IsCancellationRequested)
        {
            try
            {
                using var server = new NamedPipeServerStream(
                    PipeName, PipeDirection.In, 1, PipeTransmissionMode.Byte, PipeOptions.Asynchronous);
                await server.WaitForConnectionAsync(token);
                using var reader = new StreamReader(server);
                var command = await reader.ReadLineAsync();
                if (command == "panel") ShowPanel(); else Show();
            }
            catch (OperationCanceledException)
            {
                break;
            }
            catch (Exception)
            {
                try
                {
                    await Task.Delay(250, token);
                }
                catch (OperationCanceledException)
                {
                    break;
                }
            }
        }
    }

    private static void RunOnUi(Action action)
    {
        var app = System.Windows.Application.Current;
        if (app is null)
        {
            action();
            return;
        }
        if (app.Dispatcher.CheckAccess())
        {
            action();
        }
        else
        {
            app.Dispatcher.Invoke(action);
        }
    }
}
