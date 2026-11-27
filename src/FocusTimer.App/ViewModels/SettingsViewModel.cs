using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using FocusTimer.Core.Models;
using FocusTimer.Core.Options;
using FocusTimer.Core.Ports;
using FocusTimer.Core.Policies;
using FocusTimer.Core.Services;
using FocusTimer.App.Services;

namespace FocusTimer.App.ViewModels;

public sealed partial class SettingsViewModel : ObservableObject
{
    private readonly ISettingsStore _settingsStore;
    private readonly SessionCoordinator _coordinator;
    private readonly IdlePolicy _idlePolicy;
    private readonly IAutoStart _autoStart;
    private readonly IGlobalHotkey _hotkey;
    private readonly INotificationService _notifications;
    private readonly Lazy<AppController> _appController;

    [ObservableProperty] private string _focusMinutes = "25";
    [ObservableProperty] private string _breakMinutes = "5";
    [ObservableProperty] private string _idleMinutes = "5";
    [ObservableProperty] private bool _soundEnabled = true;
    [ObservableProperty] private bool _autoStartBreak;
    [ObservableProperty] private bool _startWithWindows;
    [ObservableProperty] private string _hotkeyKey = "F";
    [ObservableProperty] private string _databasePath = string.Empty;
    [ObservableProperty] private string _message = string.Empty;
    [ObservableProperty] private bool _hotkeyRegistered;

    public IReadOnlyList<string> HotkeyKeys { get; } = BuildHotkeyKeys();

    public SettingsViewModel(
        ISettingsStore settingsStore,
        SessionCoordinator coordinator,
        IdlePolicy idlePolicy,
        IAutoStart autoStart,
        IGlobalHotkey hotkey,
        INotificationService notifications,
        Lazy<AppController> appController)
    {
        _settingsStore = settingsStore;
        _coordinator = coordinator;
        _idlePolicy = idlePolicy;
        _autoStart = autoStart;
        _hotkey = hotkey;
        _notifications = notifications;
        _appController = appController;
        Load();
    }

    [RelayCommand]
    public void Load()
    {
        var settings = _settingsStore.Load();
        FocusMinutes = settings.FocusMinutes.ToString();
        BreakMinutes = settings.BreakMinutes.ToString();
        IdleMinutes = settings.IdleMinutes.ToString();
        SoundEnabled = settings.SoundEnabled;
        AutoStartBreak = settings.AutoStartBreak;
        StartWithWindows = _autoStart.IsEnabled;
        HotkeyKey = settings.Hotkey.Key;
        DatabasePath = _settingsStore.DatabasePath;
        Message = string.Empty;
    }

    [RelayCommand]
    private void Save()
    {
        if (!TryParse(FocusMinutes, 1, 240, out var focus)
            || !TryParse(BreakMinutes, 1, 120, out var breakMinutes)
            || !TryParse(IdleMinutes, 1, 120, out var idle))
        {
            Message = "Duraciones inválidas: usa números enteros positivos dentro de los rangos indicados.";
            return;
        }
        if (!Enum.TryParse<System.Windows.Forms.Keys>(HotkeyKey, true, out _))
        {
            Message = "El atajo debe ser una tecla válida (por ejemplo F, G o F6).";
            return;
        }

        var settings = new AppSettings
        {
            FocusMinutes = focus,
            BreakMinutes = breakMinutes,
            IdleMinutes = idle,
            SoundEnabled = SoundEnabled,
            AutoStartBreak = AutoStartBreak,
            StartWithWindows = StartWithWindows,
            Hotkey = new Hotkey(HotkeyKey.ToUpperInvariant())
        };

        _settingsStore.Save(settings);
        _coordinator.ReloadSettings();
        _idlePolicy.Threshold = TimeSpan.FromMinutes(idle);
        if (_autoStart.IsEnabled != StartWithWindows)
        {
            _autoStart.IsEnabled = StartWithWindows;
        }
        _appController.Value.RegisterHotkey(settings.Hotkey);
        HotkeyRegistered = true;
        Message = "Ajustes guardados y aplicados.";
        _notifications.Notify("Focus Timer", "Ajustes guardados.");
    }

    [RelayCommand]
    private void ClearHistory()
    {
        _settingsStore.ClearHistory();
        Message = "Historial borrado. Las reglas y los ajustes se conservan.";
        _notifications.Notify("Focus Timer", "Historial borrado.");
    }

    private static bool TryParse(string text, int min, int max, out int value) =>
        int.TryParse(text, out value) && value >= min && value <= max;

    private static IReadOnlyList<string> BuildHotkeyKeys()
    {
        var keys = new List<string>();
        for (var c = 'A'; c <= 'Z'; c++) keys.Add(c.ToString());
        for (var i = 1; i <= 12; i++) keys.Add($"F{i}");
        return keys;
    }
}
