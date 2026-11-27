using FocusTimer.Core.Models;

namespace FocusTimer.Core.Options;

public sealed class AppSettings
{
    public int FocusMinutes { get; set; } = 25;
    public int BreakMinutes { get; set; } = 5;
    public int IdleMinutes { get; set; } = 5;
    public bool SoundEnabled { get; set; } = true;
    public bool AutoStartBreak { get; set; }
    public bool StartWithWindows { get; set; }
    public Hotkey Hotkey { get; set; } = new("F");

    public AppSettings Clone() => new()
    {
        FocusMinutes = FocusMinutes,
        BreakMinutes = BreakMinutes,
        IdleMinutes = IdleMinutes,
        SoundEnabled = SoundEnabled,
        AutoStartBreak = AutoStartBreak,
        StartWithWindows = StartWithWindows,
        Hotkey = Hotkey with { }
    };

    public bool IsValid => FocusMinutes is > 0 and <= 240
        && BreakMinutes is > 0 and <= 120
        && IdleMinutes is > 0 and <= 120
        && !string.IsNullOrWhiteSpace(Hotkey.Key);
}
