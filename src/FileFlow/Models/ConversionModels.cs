namespace FileFlow.Models;

public enum OutputSizeMode { BestQuality, TargetSize }
public enum ConversionStatus { Pending, Converting, Completed, Failed, Cancelled }

public sealed class ConversionOptions
{
    public required IReadOnlyList<string> SourcePaths { get; init; }
    public required string TargetFormat { get; init; }
    public string OutputExtension { get; init; } = "";
    public string EnginePreference { get; init; } = "Auto";
    public required string OutputFolder { get; init; }
    public string? SingleOutputPath { get; init; }
    public int Quality { get; init; } = 90;
    public OutputSizeMode SizeMode { get; init; }
    public long? TargetBytes { get; init; }
    public bool AllowResize { get; init; } = true;
}

public sealed record ConversionResult(string SourcePath, string? OutputPath, long OriginalBytes,
    long FinalBytes, ConversionStatus Status, string? Error = null)
{
    public double ChangePercent => OriginalBytes == 0 ? 0 : ((double)FinalBytes / OriginalBytes - 1) * 100;
}
