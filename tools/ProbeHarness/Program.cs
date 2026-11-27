using FocusTimer.Core.Models;
using FocusTimer.Infrastructure.Adapters;

var probe = new ForegroundWindowProbe();
Console.WriteLine($"Foreground: {probe.GetForeground()}");
using var idle = new IdleProbe();
Console.WriteLine($"IdleTime: {idle.IdleTime}");
var controller = new WindowController();
controller.Minimize(IntPtr.Zero);
Console.WriteLine("WindowController: OK");
Console.WriteLine($"AutoStart enabled: {new AutoStart().IsEnabled}");
using var hotkey = new GlobalHotkey();
Console.WriteLine($"Hotkey registered: {hotkey.Register(new Hotkey("F"), () => Console.WriteLine("hotkey fired"))}");
