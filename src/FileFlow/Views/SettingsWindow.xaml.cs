using FileFlow.Models;
using FileFlow.Services;
using Microsoft.Win32;
using System.Windows;
using System.Windows.Controls;
using System.IO;

namespace FileFlow.Views;

public partial class SettingsWindow : Window
{
    private readonly AppSettings _settings; private readonly Action _apply; private bool _loaded;
    public SettingsWindow(AppSettings settings, Action apply)
    {
        InitializeComponent(); _settings = settings; _apply = apply;
        ThemeBox.SelectedIndex = settings.Theme switch { "Light" => 1, "System" => 2, _ => 0 }; OpacitySlider.Value = settings.Opacity;
        CompactCheck.IsChecked = settings.CompactMode; AlwaysOnTopCheck.IsChecked = settings.AlwaysOnTop; AnimationsCheck.IsChecked = settings.AnimationsEnabled;
        CloseToTrayCheck.IsChecked = settings.CloseToTray; NotificationsCheck.IsChecked = settings.NotificationsEnabled; QualitySlider.Value = settings.DefaultImageQuality;
        RememberFolderCheck.IsChecked = settings.RememberLastFolder; CustomFolderText.Text = settings.CustomOutputFolder; ConcurrencyBox.SelectedIndex = Math.Clamp(settings.MaximumConcurrentConversions - 1, 0, 2);
        foreach (ComboBoxItem item in OfficeEngineBox.Items) if ((string)item.Tag == settings.OfficeEnginePreference) { OfficeEngineBox.SelectedItem = item; break; }
        OfficeEngineBox.SelectedIndex = OfficeEngineBox.SelectedIndex < 0 ? 0 : OfficeEngineBox.SelectedIndex;
        OfficeCapabilitiesText.Text = new OfficeCapabilityService().Detect().Summary;
        AskEveryTimeRadio.IsChecked = settings.OutputMode == "AskEveryTime"; SameFolderRadio.IsChecked = settings.OutputMode == "SameFolder"; CustomFolderRadio.IsChecked = settings.OutputMode == "CustomFolder";
        ZonesList.ItemsSource = DropZoneDefinition.Defaults.Select(d => new ZoneItem(d.Id, d.Label, settings.DropZones.TryGetValue(d.Id, out var s) ? s.Enabled : true)).ToList();
        _loaded = true; Closing += (_, _) => SaveControls();
    }
    private void SaveControls()
    {
        if (!_loaded) return;
        _settings.Theme = ThemeBox.SelectedIndex switch { 1 => "Light", 2 => "System", _ => "Dark" }; _settings.Opacity = OpacitySlider.Value;
        _settings.CompactMode = CompactCheck.IsChecked == true; _settings.AlwaysOnTop = AlwaysOnTopCheck.IsChecked == true; _settings.AnimationsEnabled = AnimationsCheck.IsChecked == true;
        _settings.CloseToTray = CloseToTrayCheck.IsChecked == true; _settings.NotificationsEnabled = NotificationsCheck.IsChecked == true; _settings.DefaultImageQuality = (int)QualitySlider.Value;
        _settings.RememberLastFolder = RememberFolderCheck.IsChecked == true; _settings.CustomOutputFolder = CustomFolderText.Text; _settings.MaximumConcurrentConversions = ConcurrencyBox.SelectedIndex + 1;
        _settings.OfficeEnginePreference = (OfficeEngineBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "Auto";
        _settings.OutputMode = CustomFolderRadio.IsChecked == true ? "CustomFolder" : SameFolderRadio.IsChecked == true ? "SameFolder" : "AskEveryTime"; _apply();
    }
    private void OnZoneChanged(object sender, RoutedEventArgs e) { if (!_loaded || sender is not CheckBox { Tag: string id } box) return; if (!_settings.DropZones.TryGetValue(id, out var state)) _settings.DropZones[id] = state = new DropZoneState(); state.Enabled = box.IsChecked == true; _apply(); }
    private void OnResetPositions(object sender, RoutedEventArgs e) { foreach (var state in _settings.DropZones.Values) { state.Left = double.NaN; state.Top = double.NaN; } MessageBox.Show(this, "Positions will reset the next time FileFlow starts.", "FileFlow"); }
    private void OnChooseFolder(object sender, RoutedEventArgs e) { var dialog = new OpenFolderDialog { Title = "Choose default output folder", InitialDirectory = Directory.Exists(CustomFolderText.Text) ? CustomFolderText.Text : null }; if (dialog.ShowDialog(this) == true) CustomFolderText.Text = dialog.FolderName; }
    private sealed record ZoneItem(string Id, string Label, bool Enabled);
}
