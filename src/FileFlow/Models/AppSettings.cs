namespace FileFlow.Models;

public sealed class AppSettings
{
    public string Theme { get; set; } = "Dark";
    public double Opacity { get; set; } = 0.96;
    public bool CompactMode { get; set; }
    public bool AlwaysOnTop { get; set; } = true;
    public bool AnimationsEnabled { get; set; } = true;
    public bool CloseToTray { get; set; } = true;
    public bool NotificationsEnabled { get; set; } = true;
    public string OutputMode { get; set; } = "AskEveryTime";
    public string CustomOutputFolder { get; set; } = "";
    public string LastOutputFolder { get; set; } = "";
    public bool RememberLastFolder { get; set; } = true;
    public int DefaultImageQuality { get; set; } = 90;
    public int MaximumConcurrentConversions { get; set; } = 1;
    public string OfficeEnginePreference { get; set; } = "Auto";
    public Dictionary<string, DropZoneState> DropZones { get; set; } = [];
}

public sealed class DropZoneState
{
    public bool Enabled { get; set; } = true;
    public double Left { get; set; } = double.NaN;
    public double Top { get; set; } = double.NaN;
    public double Width { get; set; } = 196;
    public double Height { get; set; } = 104;
    public bool Topmost { get; set; } = true;
}
