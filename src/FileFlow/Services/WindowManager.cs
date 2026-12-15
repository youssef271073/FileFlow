using FileFlow.Models;
using FileFlow.Views;
using System.Windows;

namespace FileFlow.Services;

public sealed class WindowManager(SettingsService settingsService, AppSettings settings)
{
    private readonly List<DropZoneWindow> _windows = [];
    private SettingsWindow? _settingsWindow;
    public IReadOnlyList<DropZoneWindow> DropZones => _windows;
    public event Action? ExitRequested;

    public void CreateDropZones()
    {
        var index = 0;
        foreach (var definition in DropZoneDefinition.Defaults)
        {
            if (!settings.DropZones.TryGetValue(definition.Id, out var state))
                settings.DropZones[definition.Id] = state = new DropZoneState();
            var window = new DropZoneWindow(definition, state, settings);
            window.FilesDropped += (_, paths) => OpenConversionSettings(definition, paths);
            window.ApplicationExitRequested += (_, _) => ExitRequested?.Invoke();
            if (double.IsNaN(state.Left))
            {
                window.Left = SystemParameters.WorkArea.Right - 220 - ((index % 2) * 212);
                window.Top = SystemParameters.WorkArea.Top + 24 + ((index / 2) * 116);
            }
            _windows.Add(window);
            index++;
        }
    }

    public void ShowAll() { foreach (var window in _windows.Where(w => w.State.Enabled)) window.ShowWithoutActivation(); }
    public void HideAll() { foreach (var window in _windows) window.Hide(); }
    public void CloseAll()
    {
        _settingsWindow?.Close();
        foreach (var window in _windows) window.ClosePermanently();
        _windows.Clear();
    }
    public void OpenSettings()
    {
        if (_settingsWindow is null)
        {
            _settingsWindow = new SettingsWindow(settings, ApplySettings);
            _settingsWindow.Closed += (_, _) => _settingsWindow = null;
        }
        _settingsWindow.Show();
        _settingsWindow.Activate();
    }
    private void ApplySettings()
    {
        ThemeService.Apply(settings.Theme);
        foreach (var window in _windows)
        {
            window.Opacity = settings.Opacity; window.Topmost = settings.AlwaysOnTop;
            window.ApplyLayout(settings.CompactMode);
            if (window.State.Enabled) window.ShowWithoutActivation(); else window.Hide();
        }
    }

    private void OpenConversionSettings(DropZoneDefinition definition, IReadOnlyList<string> paths)
    {
        if (definition.Id == "office-pdf")
        {
            var picker = new DocumentActionPickerWindow(paths) { Owner = _settingsWindow };
            picker.ActionSelected += (_, action) => ShowConversionSettings(action, paths);
            picker.Show();
            picker.Activate();
            return;
        }
        ShowConversionSettings(definition, paths);
    }

    private void ShowConversionSettings(DropZoneDefinition definition, IReadOnlyList<string> paths)
    {
        var dialog = new ConversionSettingsWindow(definition, paths, settings) { Owner = _settingsWindow };
        dialog.Show();
        dialog.Activate();
    }

    public Task SaveAsync()
    {
        foreach (var window in _windows) window.CaptureState();
        return settingsService.SaveAsync(settings);
    }
}
