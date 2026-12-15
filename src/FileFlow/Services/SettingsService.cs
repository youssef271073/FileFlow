using FileFlow.Models;
using System.IO;
using System.Text.Json;

namespace FileFlow.Services;

public sealed class SettingsService
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    public string SettingsDirectory { get; }
    public string SettingsPath => Path.Combine(SettingsDirectory, "settings.json");

    public SettingsService(string? settingsDirectory = null)
    {
        if (!string.IsNullOrWhiteSpace(settingsDirectory))
        {
            SettingsDirectory = Path.GetFullPath(settingsDirectory);
            return;
        }
        var portableMarker = Path.Combine(AppContext.BaseDirectory, "portable.mode");
        SettingsDirectory = File.Exists(portableMarker)
            ? Path.Combine(AppContext.BaseDirectory, "Data")
            : Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "FileFlow");
    }

    public async Task<AppSettings> LoadAsync()
    {
        try
        {
            if (!File.Exists(SettingsPath)) return new AppSettings();
            await using var stream = File.OpenRead(SettingsPath);
            return await JsonSerializer.DeserializeAsync<AppSettings>(stream, JsonOptions) ?? new AppSettings();
        }
        catch (JsonException) { return new AppSettings(); }
        catch (IOException) { return new AppSettings(); }
        catch (UnauthorizedAccessException) { return new AppSettings(); }
    }

    public async Task SaveAsync(AppSettings settings)
    {
        Directory.CreateDirectory(SettingsDirectory);
        var temporaryPath = SettingsPath + ".tmp";
        await using (var stream = File.Create(temporaryPath))
            await JsonSerializer.SerializeAsync(stream, settings, JsonOptions);
        File.Move(temporaryPath, SettingsPath, true);
    }
}
