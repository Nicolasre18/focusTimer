using System.IO;
using System.IO.Pipes;
using System.Windows.Threading;
using FocusTimer.App.Services;
using FocusTimer.App.ViewModels;
using FocusTimer.Core.Models;
using FocusTimer.Core.Options;
using FocusTimer.Core.Policies;
using FocusTimer.Core.Ports;
using FocusTimer.Core.Services;
using FocusTimer.Infrastructure.Adapters;
using FocusTimer.Infrastructure.Persistence;
using Microsoft.Extensions.DependencyInjection;
using Application = System.Windows.Application;
using StartupEventArgs = System.Windows.StartupEventArgs;
using ExitEventArgs = System.Windows.ExitEventArgs;

namespace FocusTimer.App;

/// <summary>
/// Composition root. Owns the single-instance mutex and hands the rest of the
/// desktop plumbing to <see cref="AppController"/>.
/// </summary>
public partial class App : Application
{
    private const string MutexName = @"Local\FocusTimer.SingleInstance";
    private const string PipeName = "FocusTimer.Ipc";

    private static Mutex? _mutex;
    private static bool _ownsMutex;
    private static ServiceProvider? _services;
    private static AppController? _controller;

    protected override void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);

        _mutex = new Mutex(true, MutexName, out _ownsMutex);
        if (!_ownsMutex)
        {
            SignalExistingInstance(e.Args.Any(a => a == "--panel") ? "panel" : "show");
            Shutdown();
            return;
        }

        var services = new ServiceCollection();
        ConfigureServices(services);
        _services = services.BuildServiceProvider();
        _controller = _services.GetRequiredService<AppController>();
        _controller.Start();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _controller?.Dispose();
        _services?.Dispose();
        if (_ownsMutex)
        {
            _mutex?.ReleaseMutex();
        }
        _mutex?.Dispose();
        base.OnExit(e);
    }

    private static void ConfigureServices(IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        services.AddSingleton<IForegroundWindowProbe, ForegroundWindowProbe>();
        services.AddSingleton<IIdleProbe, IdleProbe>();
        services.AddSingleton<IWindowController, WindowController>();
        services.AddSingleton<IAutoStart, AutoStart>();
        services.AddSingleton<IGlobalHotkey, GlobalHotkey>();
        services.AddSingleton<Database>(_ => new Database());
        services.AddSingleton<ISettingsStore, SettingsStore>();
        services.AddSingleton<ISessionStore, SessionStore>();
        services.AddSingleton<IUsageStore, UsageStore>();
        services.AddSingleton<IAppRuleStore, AppRuleStore>();
        services.AddSingleton(sp => new IdlePolicy(
            TimeSpan.FromMinutes(sp.GetRequiredService<ISettingsStore>().Load().IdleMinutes)));

        services.AddSingleton<TrayNotificationService>(_ =>
            new TrayNotificationService(new DispatcherSynchronizationContext(Current.Dispatcher)));
        services.AddSingleton<INotificationService>(sp => sp.GetRequiredService<TrayNotificationService>());

        services.AddSingleton<SessionCoordinator>();
        services.AddSingleton<ISessionCoordinator>(sp => sp.GetRequiredService<SessionCoordinator>());
        services.AddSingleton<BlockingService>();
        services.AddSingleton<MonitoringService>();

        services.AddSingleton<Func<string?>>(_ => ShowCsvSaveDialog);
        services.AddSingleton(sp => new Lazy<AppController>(() => sp.GetRequiredService<AppController>()));

        services.AddSingleton<FocusViewModel>();
        services.AddSingleton<DashboardViewModel>();
        services.AddSingleton<RulesViewModel>();
        services.AddSingleton<SettingsViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<AppController>();
        services.AddSingleton<MainWindow>();
        services.AddTransient<Views.BlockOverlayWindow>();
    }

    private static string? ShowCsvSaveDialog()
    {
        var dialog = new Microsoft.Win32.SaveFileDialog
        {
            Title = "Exportar intervalos del día",
            Filter = "Archivo CSV (*.csv)|*.csv",
            FileName = $"focustimer-{DateTime.Today:yyyy-MM-dd}.csv"
        };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }

    private static void SignalExistingInstance(string command)
    {
        try
        {
            using var client = new NamedPipeClientStream(".", PipeName, PipeDirection.Out);
            client.Connect(1500);
            using var writer = new StreamWriter(client);
            writer.WriteLine(command);
            writer.Flush();
        }
        catch (Exception)
        {
            // Si la instancia anterior se está cerrando, no hay nada que mostrar.
        }
    }
}
