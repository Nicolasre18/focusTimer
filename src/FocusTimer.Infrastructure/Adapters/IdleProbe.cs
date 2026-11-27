using System.Runtime.InteropServices;
using FocusTimer.Core.Ports;
using Microsoft.Win32;

namespace FocusTimer.Infrastructure.Adapters;

public sealed class IdleProbe : IIdleProbe, IDisposable
{
    private const ulong TickWrap = (ulong)uint.MaxValue + 1;

    public IdleProbe()
    {
        SystemEvents.SessionSwitch += OnSessionSwitch;
    }

    public event EventHandler? SessionLocked;

    public TimeSpan IdleTime
    {
        get
        {
            var info = new LastInputInfo { cbSize = (uint)Marshal.SizeOf<LastInputInfo>() };
            if (!GetLastInputInfo(ref info))
            {
                return TimeSpan.Zero;
            }

            var now = (ulong)Environment.TickCount64;
            var elapsed = now >= info.dwTime
                ? now - info.dwTime
                : now + TickWrap - info.dwTime;
            return TimeSpan.FromMilliseconds(elapsed);
        }
    }

    public void Dispose() => SystemEvents.SessionSwitch -= OnSessionSwitch;

    private void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason == SessionSwitchReason.SessionLock)
        {
            SessionLocked?.Invoke(this, EventArgs.Empty);
        }
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct LastInputInfo
    {
        public uint cbSize;
        public uint dwTime;
    }

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool GetLastInputInfo(ref LastInputInfo plii);
}
