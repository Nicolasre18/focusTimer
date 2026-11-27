using FocusTimer.App.ViewModels;

namespace FocusTimer.App;

/// <summary>
/// Shell with the navigation rail. Closing is handled by AppController so the
/// session keeps running in the tray.
/// </summary>
public partial class MainWindow : System.Windows.Window
{
    public MainWindow(MainViewModel viewModel)
    {
        DataContext = viewModel;
        InitializeComponent();
    }
}
