using FileFlow.Models;
using FileFlow.Services;
using System.Collections.ObjectModel;
using System.Diagnostics;
using System.IO;
using System.Windows;

namespace FileFlow.Views;

public partial class ConversionProgressWindow : Window
{
    private readonly ConversionOptions _options; private readonly CancellationTokenSource _cancellation = new(); private bool _complete;
    private readonly ObservableCollection<Row> _rows = [];
    public ConversionProgressWindow(ConversionOptions options)
    {
        InitializeComponent(); _options = options; ResultsList.ItemsSource = _rows;
        foreach (var path in options.SourcePaths) _rows.Add(new Row(Path.GetFileName(path), $"{Path.GetExtension(path).TrimStart('.').ToUpperInvariant()} → {options.TargetFormat.ToUpperInvariant()}", "Waiting"));
        Loaded += async (_, _) => await RunAsync();
    }
    private async Task RunAsync()
    {
        var imageService = new ImageConversionService(); var officeService = new OfficeConversionService(); var capabilityService = new OfficeCapabilityService(); var results = new List<ConversionResult>();
        var work = _options.TargetFormat == "zip" ? _options.SourcePaths.Take(1).ToArray() : _options.SourcePaths.ToArray();
        for (var index = 0; index < work.Length; index++)
        {
            if (_cancellation.IsCancellationRequested) break;
            var row = _rows[index]; row.State = "Converting"; ResultsList.Items.Refresh();
            StatusText.Text = $"Processing {row.Name}";
            var current = index;
            var progress = new Progress<double>(value => { OverallProgress.Value = ((current + value) / work.Length) * 100; ProgressText.Text = $"{OverallProgress.Value:0}%"; });
            var result = capabilityService.IsOfficeAction(_options.TargetFormat)
                ? await officeService.ConvertAsync(work[index], _options, progress, _cancellation.Token)
                : await imageService.ConvertAsync(work[index], _options, progress, _cancellation.Token);
            results.Add(result);
            row.State = result.Status switch { ConversionStatus.Completed => "Done", ConversionStatus.Cancelled => "Cancelled", _ => "Failed" };
            row.Detail = result.Status == ConversionStatus.Completed ? $"{FormatBytes(result.OriginalBytes)} → {FormatBytes(result.FinalBytes)} ({FormatChange(result.ChangePercent)}){(result.Error is null ? "" : $" • {result.Error}")}" : result.Error ?? "Cancelled";
            ResultsList.Items.Refresh();
        }
        _complete = true; OverallProgress.Value = 100; ProgressText.Text = "100%"; ActionButton.Content = "Close";
        var completed = results.Count(x => x.Status == ConversionStatus.Completed); var failed = results.Count(x => x.Status == ConversionStatus.Failed);
        TitleText.Text = failed == 0 ? "Conversion complete" : "Completed with issues";
        StatusText.Text = $"{completed} completed{(failed > 0 ? $", {failed} failed" : "")}";
        OpenFolderButton.Visibility = completed > 0 ? Visibility.Visible : Visibility.Collapsed;
    }
    private void OnAction(object sender, RoutedEventArgs e) { if (_complete) Close(); else { _cancellation.Cancel(); ActionButton.IsEnabled = false; StatusText.Text = "Cancelling safely…"; } }
    private void OnOpenFolder(object sender, RoutedEventArgs e) { if (Directory.Exists(_options.OutputFolder)) Process.Start(new ProcessStartInfo("explorer.exe", _options.OutputFolder) { UseShellExecute = true }); }
    protected override void OnClosed(EventArgs e) { if (!_complete) _cancellation.Cancel(); _cancellation.Dispose(); base.OnClosed(e); }
    private static string FormatBytes(long bytes) { string[] units = ["B", "KB", "MB", "GB"]; var value = (double)bytes; var unit = 0; while (value >= 1024 && unit < 3) { value /= 1024; unit++; } return $"{value:0.##} {units[unit]}"; }
    private static string FormatChange(double value) => value <= 0 ? $"{Math.Abs(value):0.#}% smaller" : $"{value:0.#}% larger";
    private sealed class Row(string name, string detail, string state) { public string Name { get; } = name; public string Detail { get; set; } = detail; public string State { get; set; } = state; }
}
