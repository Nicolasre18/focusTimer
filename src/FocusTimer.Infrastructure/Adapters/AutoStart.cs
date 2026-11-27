using System.Diagnostics;
using FocusTimer.Core.Ports;
using Microsoft.Win32;

namespace FocusTimer.Infrastructure.Adapters;

public sealed class AutoStart : IAutoStart
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "FocusTimer";

    public bool IsEnabled
    {
        get
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey);
            return key?.GetValue(AppName) is string;
        }
        set
        {
            using var key = Registry.CurrentUser.OpenSubKey(RunKey, writable: true);
            if (key is null)
            {
                return;
            }

            if (value)
            {
                var executable = Environment.ProcessPath ?? string.Empty;
                key.SetValue(AppName, $"\"{executable}\"");
            }
            else
            {
                key.DeleteValue(AppName, throwOnMissingValue: false);
            }
        }
    }
}
