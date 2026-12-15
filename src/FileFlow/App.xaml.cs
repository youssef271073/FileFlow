using FileFlow.Services;
using FileFlow.ViewModels;
using FileFlow.Views;
using System.Windows;

namespace FileFlow;

public partial class App : System.Windows.Application
{
    private SettingsService? _settingsService;
    private WindowManager? _windowManager;
    private TrayIconService? _trayIcon;
    private bool _isExiting;

    protected override async void OnStartup(StartupEventArgs e)
    {
        base.OnStartup(e);
        _settingsService = new SettingsService();
        var settings = await _settingsService.LoadAsync();
        ThemeService.Apply(settings.Theme);

        _windowManager = new WindowManager(_settingsService, settings);
        _windowManager.ExitRequested += ExitApplication;
        _windowManager.CreateDropZones();
        _trayIcon = new TrayIconService(_windowManager, ExitApplication);
        _trayIcon.Initialize();
        _windowManager.ShowAll();
    }

    private async void ExitApplication()
    {
        if (_isExiting) return;
        _isExiting = true;
        if (_windowManager is not null) await _windowManager.SaveAsync();
        _trayIcon?.Dispose();
        _windowManager?.CloseAll();
        Shutdown();
    }

    protected override void OnExit(ExitEventArgs e)
    {
        _trayIcon?.Dispose();
        base.OnExit(e);
    }
}
