using FileFlow.Models;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;

namespace FileFlow.Views;

public partial class DocumentActionPickerWindow : Window
{
    public event EventHandler<DropZoneDefinition>? ActionSelected;

    public DocumentActionPickerWindow(IReadOnlyList<string> paths)
    {
        InitializeComponent();
        FilesText.Text = paths.Count == 1 ? Path.GetFileName(paths[0]) : $"{Path.GetFileName(paths[0])} + {paths.Count - 1} more";
        var actions = DropZoneDefinition.GetCompatibleDocumentActions(paths);
        ActionsList.ItemsSource = actions;
        HintText.Text = actions.Count == 0 ? "These files do not share a compatible conversion." : $"{actions.Count} compatible option{(actions.Count == 1 ? "" : "s")}";
        if (actions.Count == 1) ActionsList.SelectedIndex = 0;
    }

    private void OnSelectionChanged(object sender, SelectionChangedEventArgs e) => ChooseButton.IsEnabled = ActionsList.SelectedItem is DropZoneDefinition;
    private void OnChoose(object sender, RoutedEventArgs e)
    {
        if (ActionsList.SelectedItem is not DropZoneDefinition action) return;
        ActionSelected?.Invoke(this, action); Close();
    }
    private void OnChoose(object sender, MouseButtonEventArgs e) => OnChoose(sender, new RoutedEventArgs());
    private void OnCancel(object sender, RoutedEventArgs e) => Close();
}
