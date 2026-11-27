using System.Runtime.InteropServices;
using System.Windows.Forms;
using FocusTimer.Core.Models;
using FocusTimer.Core.Ports;
using WfKeys = System.Windows.Forms.Keys;

namespace FocusTimer.Infrastructure.Adapters;

public sealed class GlobalHotkey : IGlobalHotkey, IDisposable
{
    private const int WmHotkey = 0x0312;
    private const uint ModAlt = 0x0001;
    private const uint ModControl = 0x0002;
    private const uint ModShift = 0x0004;

    private HotkeyWindow? _window;
    private Action? _callback;

    public bool Register(Hotkey hotkey, Action callback)
    {
        Unregister();
        if (!Enum.TryParse<WfKeys>(hotkey.Key, true, out var key))
        {
            return false;
        }

        var window = new HotkeyWindow();
        window.HotkeyPressed += OnPressed;

        var modifiers = ModAlt | ModControl;
        if (hotkey.Shift)
        {
            modifiers |= ModShift;
        }

        if (!RegisterHotKey(window.Handle, 1, modifiers, (uint)key))
        {
            window.DestroyHandle();
            return false;
        }

        _window = window;
        _callback = callback;
        return true;
    }

    public void Unregister()
    {
        if (_window is not null)
        {
            _window.HotkeyPressed -= OnPressed;
            UnregisterHotKey(_window.Handle, 1);
            _window.DestroyHandle();
            _window = null;
        }
        _callback = null;
    }

    public void Dispose() => Unregister();

    private void OnPressed(object? sender, EventArgs e) => _callback?.Invoke();

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool RegisterHotKey(IntPtr hWnd, int id, uint fsModifiers, uint vk);

    [DllImport("user32.dll", SetLastError = true)]
    private static extern bool UnregisterHotKey(IntPtr hWnd, int id);

    private sealed class HotkeyWindow : NativeWindow
    {
        public event EventHandler? HotkeyPressed;

        public HotkeyWindow()
        {
            var parameters = new CreateParams { Caption = "FocusTimerHotkeyWindow" };
            CreateHandle(parameters);
        }

        protected override void WndProc(ref Message m)
        {
            if (m.Msg == WmHotkey)
            {
                HotkeyPressed?.Invoke(this, EventArgs.Empty);
            }
            base.WndProc(ref m);
        }
    }
}
