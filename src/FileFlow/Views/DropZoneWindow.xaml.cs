using FileFlow.Models;
using FileFlow.ViewModels;
using System.ComponentModel;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using DragEventArgs = System.Windows.DragEventArgs;
using DataFormats = System.Windows.DataFormats;
using DragDropEffects = System.Windows.DragDropEffects;
using Brush = System.Windows.Media.Brush;

namespace FileFlow.Views;

public partial class DropZoneWindow : Window
{
    private readonly DropZoneViewModel _viewModel;
    public DropZoneState State { get; }
    public event EventHandler<IReadOnlyList<string>>? FilesDropped;
    public event EventHandler? ApplicationExitRequested;

    public DropZoneWindow(DropZoneDefinition definition, DropZoneState state, AppSettings settings)
    {
        InitializeComponent(); State = state;
        _viewModel = new DropZoneViewModel(definition); DataContext = _viewModel;
        Width = state.Width; Height = state.Height; Topmost = settings.AlwaysOnTop && state.Topmost; Opacity = settings.Opacity; ApplyLayout(settings.CompactMode);
        if (!double.IsNaN(state.Left)) { Left = state.Left; Top = state.Top; }
    }
    public void ShowWithoutActivation()
    {
        if (!IsVisible) Show();
        var handle = new WindowInteropHelper(this).Handle;
        var preference = 2; // DWMWCP_ROUND; ignored by Windows 10.
        NativeMethods.DwmSetWindowAttribute(handle, 33, ref preference, sizeof(int));
        NativeMethods.ShowWindow(handle, NativeMethods.SW_SHOWNOACTIVATE);
    }
    public void ApplyLayout(bool compact)
    {
        MinHeight = compact ? 62 : 82;
        Height = compact ? Math.Min(76, Height) : Math.Max(96, Height);
    }
    private static string[] GetPaths(DragEventArgs e) => e.Data.GetDataPresent(DataFormats.FileDrop)
        ? (string[])(e.Data.GetData(DataFormats.FileDrop) ?? Array.Empty<string>()) : [];
    private void OnDragEnter(object sender, DragEventArgs e) => UpdateDrag(e);
    private void OnDragOver(object sender, DragEventArgs e) => UpdateDrag(e);
    private void UpdateDrag(DragEventArgs e)
    {
        var valid = _viewModel.Accepts(GetPaths(e)); e.Effects = valid ? DragDropEffects.Copy : DragDropEffects.None;
        _viewModel.IsDragOver = valid; _viewModel.Status = valid ? "Release to process" : "Unsupported file type";
        Shell.BorderBrush = (Brush)FindResource(valid ? "AccentBrush" : "DangerBrush"); e.Handled = true;
    }
    private void OnDragLeave(object sender, DragEventArgs e) => ResetDrag();
    private void OnDrop(object sender, DragEventArgs e)
    {
        var paths = GetPaths(e); var valid = _viewModel.Accepts(paths);
        _viewModel.Status = valid ? $"{paths.Length} file{(paths.Length == 1 ? "" : "s")} ready" : "Drop rejected";
        ResetHighlight(); e.Handled = true;
        if (valid) FilesDropped?.Invoke(this, paths);
    }
    private void ResetDrag() { _viewModel.Status = "Drop files here"; ResetHighlight(); }
    private void ResetHighlight() { _viewModel.IsDragOver = false; Shell.BorderBrush = (Brush)FindResource("BorderBrush"); }
    private void OnMouseLeftButtonDown(object sender, MouseButtonEventArgs e) { if (e.ButtonState == MouseButtonState.Pressed) DragMove(); }
    private bool _isApplicationClosing;
    private void OnHide(object sender, RoutedEventArgs e) { Hide(); e.Handled = true; }
    private void OnExitApplication(object sender, RoutedEventArgs e) { ApplicationExitRequested?.Invoke(this, EventArgs.Empty); e.Handled = true; }
    private void OnClosing(object? sender, CancelEventArgs e)
    {
        if (_isApplicationClosing) return;
        e.Cancel = true;
        Hide();
    }
    public void ClosePermanently()
    {
        _isApplicationClosing = true;
        Close();
    }
    public void CaptureState()
    {
        if (WindowState == WindowState.Normal) { State.Left = Left; State.Top = Top; State.Width = Width; State.Height = Height; }
        State.Topmost = Topmost;
    }
    private static class NativeMethods
    {
        public const int SW_SHOWNOACTIVATE = 4;
        [System.Runtime.InteropServices.DllImport("user32.dll")] public static extern bool ShowWindow(IntPtr hWnd, int nCmdShow);
        [System.Runtime.InteropServices.DllImport("dwmapi.dll")] public static extern int DwmSetWindowAttribute(IntPtr hWnd, int attribute, ref int value, int size);
    }
}
