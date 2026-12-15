using System.Windows;

namespace FileFlow.Services;

public static class ThemeService
{
    public static void Apply(string theme)
    {
        if (theme.Equals("System", StringComparison.OrdinalIgnoreCase))
            theme = Microsoft.Win32.Registry.GetValue(@"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 0) is int value && value != 0 ? "Light" : "Dark";
        var dictionaries = System.Windows.Application.Current.Resources.MergedDictionaries;
        dictionaries.Clear();
        dictionaries.Add(new ResourceDictionary
        {
            Source = new Uri($"/FileFlow;component/Themes/{(theme.Equals("Light", StringComparison.OrdinalIgnoreCase) ? "Light" : "Dark")}.xaml", UriKind.Relative)
        });
    }
}
