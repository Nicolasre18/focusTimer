using System.Collections.Concurrent;
using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;
using FocusTimer.Core.Models;
using FocusTimer.Core.Ports;

namespace FocusTimer.Infrastructure.Adapters;

public sealed class ForegroundWindowProbe : IForegroundWindowProbe
{
    private const int MaxTitleLength = 256;
    private readonly ConcurrentDictionary<int, string> _processNames = new();
    private readonly string _ownProcess = Process.GetCurrentProcess().ProcessName + ".exe";

    public ForegroundInfo? GetForeground()
    {
        var handle = GetForegroundWindow();
        if (handle == IntPtr.Zero || IsShellWindow(handle))
        {
            return null;
        }

        _ = GetWindowThreadProcessId(handle, out var pid);
        if (pid == 0)
        {
            return null;
        }

        var processName = ResolveProcessName((int)pid);
        if (processName is null || processName.Equals(_ownProcess, StringComparison.OrdinalIgnoreCase))
        {
            return null;
        }

        var title = ReadTitle(handle);
        if (processName.Equals("explorer.exe", StringComparison.OrdinalIgnoreCase)
            && (title.Length == 0 || title.Equals("Program Manager", StringComparison.OrdinalIgnoreCase)))
        {
            return null;
        }

        return new ForegroundInfo(handle, processName, title);
    }

    private string? ResolveProcessName(int pid) => _processNames.GetOrAdd(pid, id =>
    {
        try
        {
            using var process = Process.GetProcessById(id);
            return process.ProcessName + ".exe";
        }
        catch (ArgumentException)
        {
            return string.Empty;
        }
        catch (InvalidOperationException)
        {
            return string.Empty;
        }
    });

    private static bool IsShellWindow(IntPtr handle)
    {
        var buffer = new StringBuilder(64);
        _ = GetClassName(handle, buffer, buffer.Capacity);
        var className = buffer.ToString();
        return className is "Progman" or "WorkerW" or "Shell_TrayWnd";
    }

    private static string ReadTitle(IntPtr handle)
    {
        var buffer = new StringBuilder(MaxTitleLength + 1);
        _ = GetWindowText(handle, buffer, buffer.Capacity);
        var text = buffer.ToString();
        return text.Length > MaxTitleLength ? text[..MaxTitleLength] : text;
    }

    [DllImport("user32.dll")]
    private static extern IntPtr GetForegroundWindow();

    [DllImport("user32.dll")]
    private static extern uint GetWindowThreadProcessId(IntPtr hWnd, out uint processId);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetWindowText(IntPtr hWnd, StringBuilder text, int maxCount);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern int GetClassName(IntPtr hWnd, StringBuilder className, int maxCount);
}
