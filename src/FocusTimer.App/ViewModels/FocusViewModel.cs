using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FocusTimer.Core.Models;
using FocusTimer.Core.Ports;
using FocusTimer.Core.Services;
using System.Windows.Threading;

namespace FocusTimer.App.ViewModels;

/// <summary>
/// Drives the precision dial. A dispatcher timer only repaints; all elapsed
/// time comes from the coordinator, which uses the wall clock.
/// </summary>
public sealed partial class FocusViewModel : ObservableObject, IDisposable
{
    private readonly ISessionCoordinator _coordinator;
    private readonly MonitoringService _monitoring;
    private readonly DispatcherTimer _timer;

    [ObservableProperty] private string _remainingText = "25:00";
    [ObservableProperty] private double _progress;
    [ObservableProperty] private string _stateLabel = "LISTO";
    [ObservableProperty] private string _stateDetail = "Inicia un bloque cuando estés listo.";
    [ObservableProperty] private string _activeProcess = "—";
    [ObservableProperty] private string _activeTitle = "Sin aplicación observada";
    [ObservableProperty] private bool _isFocus = true;
    [ObservableProperty] private bool _canStart = true;
    [ObservableProperty] private bool _canPause;
    [ObservableProperty] private bool _canResume;
    [ObservableProperty] private bool _canStop;
    [ObservableProperty] private bool _canBreak = true;

    public FocusViewModel(ISessionCoordinator coordinator, MonitoringService monitoring)
    {
        _coordinator = coordinator;
        _monitoring = monitoring;
        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromMilliseconds(250)
        };
        _timer.Tick += OnTick;
        _timer.Start();
        Update();
    }

    private void OnTick(object? sender, EventArgs e) => Update();

    private void Update()
    {
        var state = _coordinator.State;
        var session = _coordinator.Current;
        var remaining = _coordinator.Remaining;

        if (session is null)
        {
            var plannedMinutes = state == SessionState.BreakRunning || state == SessionState.BreakPaused
                ? _coordinator.Settings.BreakMinutes
                : _coordinator.Settings.FocusMinutes;
            RemainingText = $"{plannedMinutes:00}:00";
            Progress = 0;
        }
        else
        {
            RemainingText = Format(remaining);
            var planned = Math.Max(1, session.PlannedSeconds);
            Progress = Math.Clamp(1 - remaining.TotalSeconds / planned, 0, 1);
        }

        IsFocus = state is SessionState.FocusRunning or SessionState.FocusPaused;
        (StateLabel, StateDetail) = state switch
        {
            SessionState.FocusRunning => ("ENFOQUE EN CURSO", "Observando la aplicación activa. Bloqueo activo."),
            SessionState.FocusPaused => ("ENFOQUE EN PAUSA", "El contador está congelado. Reanuda al volver."),
            SessionState.BreakRunning => ("DESCANSO EN CURSO", "Solo se registra la actividad; no hay bloqueo."),
            SessionState.BreakPaused => ("DESCANSO EN PAUSA", "El descanso está detenido."),
            _ => ("LISTO", "Inicia un bloque cuando estés listo.")
        };

        CanStart = state == SessionState.Idle;
        CanBreak = state == SessionState.Idle;
        CanPause = state is SessionState.FocusRunning or SessionState.BreakRunning;
        CanResume = state is SessionState.FocusPaused or SessionState.BreakPaused;
        CanStop = state != SessionState.Idle;

        StartFocusCommand.NotifyCanExecuteChanged();
        StartBreakCommand.NotifyCanExecuteChanged();
        PauseCommand.NotifyCanExecuteChanged();
        ResumeCommand.NotifyCanExecuteChanged();
        StopCommand.NotifyCanExecuteChanged();

        var foreground = _monitoring.LastForeground;
        if (foreground is null || foreground.IsEmpty)
        {
            ActiveProcess = "—";
            ActiveTitle = "Sin aplicación observada";
        }
        else
        {
            ActiveProcess = foreground.ProcessName;
            ActiveTitle = Trim(foreground.Title, 90);
        }

        _coordinator.RefreshTray();
    }

    [RelayCommand(CanExecute = nameof(CanStart))]
    private void StartFocus() => _coordinator.StartFocus();

    [RelayCommand(CanExecute = nameof(CanBreak))]
    private void StartBreak() => _coordinator.StartBreak();

    [RelayCommand(CanExecute = nameof(CanPause))]
    private void Pause() => _coordinator.Pause();

    [RelayCommand(CanExecute = nameof(CanResume))]
    private void Resume() => _coordinator.Resume();

    [RelayCommand(CanExecute = nameof(CanStop))]
    private void Stop() => _coordinator.Stop();

    public void Dispose() => _timer.Stop();

    private static string Format(TimeSpan value) =>
        $"{(int)Math.Floor(value.TotalMinutes):00}:{value.Seconds:00}";

    private static string Trim(string text, int max) =>
        string.IsNullOrWhiteSpace(text) ? "Sin título" : text.Length <= max ? text : text[..max] + "…";
}
