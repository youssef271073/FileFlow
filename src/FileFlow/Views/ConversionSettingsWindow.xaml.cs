using FileFlow.Models;
using FileFlow.Services;
using Microsoft.Win32;
using System.IO;
using System.Windows;
using System.Windows.Controls;

namespace FileFlow.Views;

public partial class ConversionSettingsWindow : Window
{
    private readonly DropZoneDefinition _definition; private readonly IReadOnlyList<string> _paths; private readonly AppSettings _settings;
    private readonly OfficeCapabilityService _officeCapabilities = new();
    public ConversionSettingsWindow(DropZoneDefinition definition, IReadOnlyList<string> paths, AppSettings settings)
    {
        InitializeComponent(); _definition = definition; _paths = paths; _settings = settings;
        var first = new FileInfo(paths[0]); FileNameText.Text = paths.Count == 1 ? first.Name : $"{first.Name} + {paths.Count - 1} more";
        FileDetailText.Text = $"{first.Extension.TrimStart('.').ToUpperInvariant()} • {FormatBytes(first.Length)}";
        FormatText.Text = definition.OutputExtension.TrimStart('.').ToUpperInvariant(); SummaryText.Text = paths.Count == 1 ? "Review the output before conversion" : $"Batch conversion • {paths.Count} files";
        QualitySlider.Value = settings.DefaultImageQuality;
        SelectOutputMode(settings.OutputMode); UpdateFolder();
        if (_officeCapabilities.IsOfficeAction(definition.Id))
        {
            var capability = _officeCapabilities.Resolve(definition.Id, settings.OfficeEnginePreference);
            CapabilityText.Text = capability.Message; ConvertButton.IsEnabled = capability.Available;
            if (definition.Id is "docx-txt" or "docx-html" or "pdf-docx" or "ppt-png" or "ppt-jpg")
            { TargetSizeRadio.IsEnabled = false; AllowResizeCheck.IsEnabled = false; }
        }
        else if (!ImageConversionService.Supports(definition.Id))
        { CapabilityText.Text = $"{definition.Label} requires an external conversion engine that is not packaged in this build."; ConvertButton.IsEnabled = false; }
        else if (definition.Id is "png" or "bmp" or "tiff") CapabilityText.Text = "This format uses lossless encoding; a custom target size cannot be guaranteed.";
    }
    private void SelectOutputMode(string mode) { foreach (ComboBoxItem item in OutputModeBox.Items) if ((string)item.Tag == mode) { OutputModeBox.SelectedItem = item; return; } OutputModeBox.SelectedIndex = 0; }
    private void OnOutputModeChanged(object sender, SelectionChangedEventArgs e) { if (!IsLoaded) return; _settings.OutputMode = SelectedMode; UpdateFolder(); }
    private string SelectedMode => (OutputModeBox.SelectedItem as ComboBoxItem)?.Tag?.ToString() ?? "AskEveryTime";
    private void UpdateFolder() => FolderText.Text = SelectedMode switch { "SameFolder" => Path.GetDirectoryName(_paths[0])!, "CustomFolder" => _settings.CustomOutputFolder, _ => _settings.LastOutputFolder };
    private void OnBrowse(object sender, RoutedEventArgs e)
    {
        var dialog = new OpenFolderDialog { Title = "Choose FileFlow output folder", InitialDirectory = Directory.Exists(FolderText.Text) ? FolderText.Text : null };
        if (dialog.ShowDialog(this) == true) { FolderText.Text = dialog.FolderName; _settings.LastOutputFolder = dialog.FolderName; if (SelectedMode == "CustomFolder") _settings.CustomOutputFolder = dialog.FolderName; }
    }
    private void OnQualityChanged(object sender, RoutedPropertyChangedEventArgs<double> e) { if (QualityText is not null) QualityText.Text = $"{e.NewValue:0}%"; }
    private void OnSizeModeChanged(object sender, RoutedEventArgs e) { if (TargetSizePanel is not null) TargetSizePanel.IsEnabled = TargetSizeRadio.IsChecked == true; }
    private void OnCancel(object sender, RoutedEventArgs e) => Close();
    private void OnConvert(object sender, RoutedEventArgs e)
    {
        var destination = ResolveDestination(); if (destination is null) return;
        long? target = null;
        if (TargetSizeRadio.IsChecked == true)
        {
            if (!double.TryParse(TargetSizeText.Text, out var value) || value <= 0) { MessageBox.Show(this, "Enter a valid positive target size.", "FileFlow"); return; }
            var multiplier = TargetUnitBox.SelectedIndex switch { 0 => 1024d, 2 => 1024d * 1024 * 1024, _ => 1024d * 1024 };
            target = checked((long)(value * multiplier));
        }
        _settings.DefaultImageQuality = (int)QualitySlider.Value;
        var options = new ConversionOptions { SourcePaths = _paths, TargetFormat = _definition.Id, OutputExtension = _definition.OutputExtension, EnginePreference = _settings.OfficeEnginePreference, OutputFolder = destination.Value.Folder, SingleOutputPath = destination.Value.FilePath, Quality = (int)QualitySlider.Value, SizeMode = target.HasValue ? OutputSizeMode.TargetSize : OutputSizeMode.BestQuality, TargetBytes = target, AllowResize = AllowResizeCheck.IsChecked == true };
        new ConversionProgressWindow(options).Show(); Close();
    }
    private (string Folder, string? FilePath)? ResolveDestination()
    {
        if (SelectedMode == "SameFolder") return (Path.GetDirectoryName(_paths[0])!, null);
        if (SelectedMode == "CustomFolder" && Directory.Exists(_settings.CustomOutputFolder)) return (_settings.CustomOutputFolder, null);
        if (_definition.Id is "ppt-png" or "ppt-jpg")
        {
            var slidesFolder = new OpenFolderDialog { Title = "Choose a folder for exported slide images", InitialDirectory = Directory.Exists(_settings.LastOutputFolder) ? _settings.LastOutputFolder : null };
            if (slidesFolder.ShowDialog(this) != true) return null; _settings.LastOutputFolder = slidesFolder.FolderName; return (slidesFolder.FolderName, null);
        }
        if (_paths.Count == 1 || _definition.Id == "zip")
        {
            var extension = _definition.OutputExtension;
            var save = new SaveFileDialog { Title = "Save converted file", DefaultExt = extension, AddExtension = true, FileName = OutputPathService.GetConvertedBaseName(_paths[0]) + extension, InitialDirectory = Directory.Exists(_settings.LastOutputFolder) ? _settings.LastOutputFolder : null, Filter = $"{extension.TrimStart('.').ToUpperInvariant()} file|*{extension}|All files|*.*" };
            if (save.ShowDialog(this) != true) return null;
            if (File.Exists(save.FileName)) { MessageBox.Show(this, "Choose a new filename. FileFlow never overwrites an existing file.", "FileFlow"); return null; }
            var folder = Path.GetDirectoryName(save.FileName)!; _settings.LastOutputFolder = folder; return (folder, save.FileName);
        }
        var dialog = new OpenFolderDialog { Title = "Save converted files", InitialDirectory = Directory.Exists(_settings.LastOutputFolder) ? _settings.LastOutputFolder : null };
        if (dialog.ShowDialog(this) != true) return null; _settings.LastOutputFolder = dialog.FolderName; return (dialog.FolderName, null);
    }
    private static string FormatBytes(long bytes) { string[] units = ["B", "KB", "MB", "GB"]; var value = (double)bytes; var unit = 0; while (value >= 1024 && unit < 3) { value /= 1024; unit++; } return $"{value:0.##} {units[unit]}"; }
}
