using System.Runtime.InteropServices;
using FocusTimer.Core.Ports;

namespace FocusTimer.Infrastructure.Adapters;

public sealed class WindowController : IWindowController
{
    private const int SwMinimize = 6;
    private const uint WmClose = 0x0010;

    public void Minimize(IntPtr handle)
    {
        if (handle != IntPtr.Zero)
        {
            ShowWindow(handle, SwMinimize);
        }
    }

    public void Close(IntPtr handle)
    {
        if (handle != IntPtr.Zero)
        {
            PostMessage(handle, WmClose, IntPtr.Zero, IntPtr.Zero);
        }
    }

    [DllImport("user32.dll")]
    private static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern bool PostMessage(IntPtr hWnd, uint msg, IntPtr wParam, IntPtr lParam);
}
