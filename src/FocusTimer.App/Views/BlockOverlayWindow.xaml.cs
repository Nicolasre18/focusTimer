using FocusTimer.Core.Models;
using System.Windows.Threading;

namespace FocusTimer.App.Views;

public partial class BlockOverlayWindow : System.Windows.Window
{
    private readonly DispatcherTimer _timer;

    public BlockOverlayWindow()
    {
        InitializeComponent();
        _timer = new DispatcherTimer(DispatcherPriority.Background)
        {
            Interval = TimeSpan.FromSeconds(4)
        };
        _timer.Tick += (_, _) => Hide();
    }

    /// <summary>
    /// Reuses one always-on-top window: repeated interceptions only refresh its
    /// content and restart the countdown, never stack overlays.
    /// </summary>
    public void ShowBlocked(string processName, string title, BlockAction action)
    {
        ProcessText.Text = processName;
        var verb = action == BlockAction.Close ? "cerrada" : "minimizada";
        MessageText.Text = $"Vuelve al enfoque. Ventana {verb}: {Trim(title, 90)}";
        if (!IsVisible)
        {
            Show();
        }
        Topmost = true;
        _timer.Stop();
        _timer.Start();
    }

    private static string Trim(string text, int max) =>
        string.IsNullOrWhiteSpace(text) ? "sin título" : text.Length <= max ? text : text[..max] + "…";
}
