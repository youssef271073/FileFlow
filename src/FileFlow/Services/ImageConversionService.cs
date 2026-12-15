using FileFlow.Models;
using System.IO;
using System.IO.Compression;
using System.Windows.Media;
using System.Windows.Media.Imaging;

namespace FileFlow.Services;

public sealed class ImageConversionService
{
    public static bool Supports(string format) => format is "png" or "jpg" or "bmp" or "tiff" or "zip";

    public async Task<ConversionResult> ConvertAsync(string sourcePath, ConversionOptions options, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        var originalBytes = new FileInfo(sourcePath).Length;
        string? temporaryPath = null;
        try
        {
            cancellationToken.ThrowIfCancellationRequested();
            progress?.Report(0.05);
            var output = options.SingleOutputPath ?? OutputPathService.GetUniquePath(options.OutputFolder,
                OutputPathService.GetConvertedBaseName(sourcePath), options.TargetFormat == "jpg" ? ".jpg" : "." + options.TargetFormat);
            temporaryPath = Path.Combine(Path.GetDirectoryName(output)!, $".fileflow-{Guid.NewGuid():N}.tmp");
            if (options.TargetFormat == "zip")
            {
                await CreateZipAsync(options.SourcePaths, temporaryPath, cancellationToken);
                File.Move(temporaryPath, output, false); temporaryPath = null;
                return new(sourcePath, output, originalBytes, new FileInfo(output).Length, ConversionStatus.Completed);
            }
            await Task.Run(() => ConvertImage(sourcePath, temporaryPath, options, progress, cancellationToken), cancellationToken);
            File.Move(temporaryPath, output, false); temporaryPath = null;
            return new(sourcePath, output, originalBytes, new FileInfo(output).Length, ConversionStatus.Completed);
        }
        catch (OperationCanceledException) { return new(sourcePath, null, originalBytes, 0, ConversionStatus.Cancelled); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or NotSupportedException or InvalidOperationException)
        { return new(sourcePath, null, originalBytes, 0, ConversionStatus.Failed, ex.Message); }
        finally
        {
            if (temporaryPath is not null) try { File.Delete(temporaryPath); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }

    private static void ConvertImage(string source, string output, ConversionOptions options, IProgress<double>? progress, CancellationToken token)
    {
        using var input = new FileStream(source, FileMode.Open, FileAccess.Read, FileShare.Read);
        var decoder = BitmapDecoder.Create(input, BitmapCreateOptions.PreservePixelFormat, BitmapCacheOption.OnLoad);
        var frame = decoder.Frames[0];
        token.ThrowIfCancellationRequested(); progress?.Report(0.25);
        if (options.TargetFormat == "jpg" && options.SizeMode == OutputSizeMode.TargetSize && options.TargetBytes is > 0)
        {
            EncodeJpegToTarget(frame, output, options, progress, token); return;
        }
        Encode(frame, output, options.TargetFormat, options.Quality);
        progress?.Report(1);
    }

    private static void EncodeJpegToTarget(BitmapSource original, string output, ConversionOptions options, IProgress<double>? progress, CancellationToken token)
    {
        var current = original;
        for (var resizeAttempt = 0; resizeAttempt < (options.AllowResize ? 5 : 1); resizeAttempt++)
        {
            byte[]? best = null;
            var low = 20; var high = 95;
            for (var attempt = 0; attempt < 7 && low <= high; attempt++)
            {
                token.ThrowIfCancellationRequested();
                var quality = (low + high) / 2;
                var bytes = EncodeToBytes(current, "jpg", quality);
                if (bytes.LongLength <= options.TargetBytes) { best = bytes; low = quality + 1; }
                else high = quality - 1;
                progress?.Report(0.3 + ((resizeAttempt * 7 + attempt + 1) / 35d) * 0.65);
            }
            if (best is not null) { File.WriteAllBytes(output, best); progress?.Report(1); return; }
            if (!options.AllowResize) break;
            var scale = 0.82;
            current = new TransformedBitmap(current, new ScaleTransform(scale, scale));
            current.Freeze();
        }
        throw new InvalidOperationException("The requested target size could not be reached without excessive quality loss.");
    }

    private static byte[] EncodeToBytes(BitmapSource source, string format, int quality)
    {
        using var stream = new MemoryStream();
        CreateEncoder(format, quality, source).Save(stream); return stream.ToArray();
    }

    private static void Encode(BitmapSource source, string output, string format, int quality)
    {
        using var stream = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        CreateEncoder(format, quality, source).Save(stream);
    }

    private static BitmapEncoder CreateEncoder(string format, int quality, BitmapSource source)
    {
        BitmapEncoder encoder = format switch
        {
            "png" => new PngBitmapEncoder(), "jpg" => new JpegBitmapEncoder { QualityLevel = Math.Clamp(quality, 1, 100) },
            "bmp" => new BmpBitmapEncoder(), "tiff" => new TiffBitmapEncoder { Compression = TiffCompressOption.Zip },
            _ => throw new NotSupportedException($"The {format.ToUpperInvariant()} encoder is not installed.")
        };
        encoder.Frames.Add(BitmapFrame.Create(source)); return encoder;
    }

    private static async Task CreateZipAsync(IReadOnlyList<string> sources, string output, CancellationToken token)
    {
        await using var file = new FileStream(output, FileMode.CreateNew, FileAccess.Write, FileShare.None, 81920, true);
        using var archive = new ZipArchive(file, ZipArchiveMode.Create, false);
        foreach (var source in sources)
        {
            token.ThrowIfCancellationRequested();
            var entry = archive.CreateEntry(Path.GetFileName(source), CompressionLevel.Optimal);
            await using var entryStream = entry.Open(); await using var input = File.OpenRead(source);
            await input.CopyToAsync(entryStream, token);
        }
    }
}
