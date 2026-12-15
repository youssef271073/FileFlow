using FileFlow.Models;
using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;

namespace FileFlow.Services;

public sealed class OfficeConversionService
{
    private readonly OfficeCapabilityService _capabilities = new();

    public Task<ConversionResult> ConvertAsync(string sourcePath, ConversionOptions options, IProgress<double>? progress, CancellationToken cancellationToken)
    {
        var resolved = _capabilities.Resolve(options.TargetFormat, options.EnginePreference);
        if (!resolved.Available) return Task.FromResult(new ConversionResult(sourcePath, null, new FileInfo(sourcePath).Length, 0, ConversionStatus.Failed, resolved.Message));
        return resolved.Engine == OfficeEngineKind.LibreOffice
            ? ConvertWithLibreOfficeAsync(sourcePath, options, progress, cancellationToken)
            : RunStaAsync(() => ConvertWithMicrosoftOffice(sourcePath, options, progress, cancellationToken));
    }

    private static Task<ConversionResult> RunStaAsync(Func<ConversionResult> operation)
    {
        var completion = new TaskCompletionSource<ConversionResult>(TaskCreationOptions.RunContinuationsAsynchronously);
        var thread = new Thread(() => { try { completion.SetResult(operation()); } catch (Exception ex) { completion.SetException(ex); } }) { IsBackground = true, Name = "FileFlow Office conversion" };
        thread.SetApartmentState(ApartmentState.STA); thread.Start(); return completion.Task;
    }

    private static ConversionResult ConvertWithMicrosoftOffice(string source, ConversionOptions options, IProgress<double>? progress, CancellationToken token)
    {
        var original = new FileInfo(source).Length; string? temporary = null; string? final = null;
        try
        {
            token.ThrowIfCancellationRequested(); progress?.Report(0.08);
            if (options.TargetFormat is "ppt-png" or "ppt-jpg")
            {
                var outputName = OutputPathService.GetConvertedBaseName(source) + " slides";
                temporary = Path.Combine(options.OutputFolder, $"FileFlow export {Guid.NewGuid():N}"); Directory.CreateDirectory(temporary);
                ExportPowerPoint(source, temporary, options.TargetFormat == "ppt-png" ? 18 : 17, progress, token);
                final = MoveToUniqueDirectory(temporary, options.OutputFolder, outputName); temporary = null;
                return new(source, final, original, TryGetDirectorySize(final), ConversionStatus.Completed);
            }
            var extension = options.OutputExtension;
            final = options.SingleOutputPath ?? OutputPathService.GetUniquePath(options.OutputFolder, OutputPathService.GetConvertedBaseName(source), extension);
            temporary = Path.Combine(Path.GetDirectoryName(final)!, $".fileflow-{Guid.NewGuid():N}{extension}");
            switch (options.TargetFormat)
            {
                case "word-pdf": ExportWord(source, temporary, 17, options.SizeMode == OutputSizeMode.TargetSize, progress, token); break;
                case "docx-txt": ExportWord(source, temporary, 2, false, progress, token); break;
                case "docx-html": ExportWord(source, temporary, 8, false, progress, token); break;
                case "pdf-docx": ExportWord(source, temporary, 16, false, progress, token); break;
                case "ppt-pdf": ExportPowerPoint(source, temporary, 32, progress, token); break;
                case "excel-pdf": ExportExcel(source, temporary, options.SizeMode == OutputSizeMode.TargetSize, progress, token); break;
                default: throw new NotSupportedException("This Office conversion is not supported.");
            }
            token.ThrowIfCancellationRequested(); File.Move(temporary, final, false); temporary = null; progress?.Report(1);
            return new(source, final, original, new FileInfo(final).Length, ConversionStatus.Completed,
                options.TargetBytes is > 0 && new FileInfo(final).Length > options.TargetBytes ? "The engine preserved readability but could not reach the requested target size." : null);
        }
        catch (OperationCanceledException) { return new(source, null, original, 0, ConversionStatus.Cancelled); }
        catch (Exception ex) when (ex is COMException or IOException or UnauthorizedAccessException or InvalidOperationException)
        { return new(source, null, original, 0, ConversionStatus.Failed, FriendlyMessage(ex)); }
        finally
        {
            if (temporary is not null) try { if (Directory.Exists(temporary)) Directory.Delete(temporary, true); else File.Delete(temporary); } catch { }
        }
    }

    private static void ExportWord(string source, string output, int format, bool optimizeForScreen, IProgress<double>? progress, CancellationToken token)
    {
        object? app = null, document = null, documents = null;
        try
        {
            app = Activator.CreateInstance(Type.GetTypeFromProgID("Word.Application") ?? throw new InvalidOperationException("Microsoft Word is not installed."));
            dynamic word = app ?? throw new InvalidOperationException("Microsoft Word could not be started."); word.Visible = false; word.DisplayAlerts = 0; word.AutomationSecurity = 3; documents = word.Documents;
            dynamic docs = documents; document = docs.Open(FileName: source, ConfirmConversions: false, ReadOnly: true, AddToRecentFiles: false, Visible: false, OpenAndRepair: true);
            progress?.Report(0.35); token.ThrowIfCancellationRequested(); dynamic doc = document;
            if (format == 17) doc.ExportAsFixedFormat(OutputFileName: output, ExportFormat: 17, OpenAfterExport: false, OptimizeFor: optimizeForScreen ? 1 : 0, Range: 0, Item: 0, IncludeDocProps: true, KeepIRM: true, CreateBookmarks: 1, DocStructureTags: true, BitmapMissingFonts: true, UseISO19005_1: false);
            else doc.SaveAs2(FileName: output, FileFormat: format, AddToRecentFiles: false);
            progress?.Report(0.9);
        }
        finally
        {
            try { if (document is not null) ((dynamic)document).Close(SaveChanges: false); } catch { }
            try { if (app is not null) ((dynamic)app).Quit(SaveChanges: false); } catch { }
            Release(document); Release(documents); Release(app);
        }
    }

    private static void ExportPowerPoint(string source, string output, int format, IProgress<double>? progress, CancellationToken token)
    {
        object? app = null, presentation = null, presentations = null;
        try
        {
            app = Activator.CreateInstance(Type.GetTypeFromProgID("PowerPoint.Application") ?? throw new InvalidOperationException("Microsoft PowerPoint is not installed."));
            dynamic powerpoint = app ?? throw new InvalidOperationException("Microsoft PowerPoint could not be started."); powerpoint.DisplayAlerts = 1; powerpoint.AutomationSecurity = 3; presentations = powerpoint.Presentations;
            presentation = ((dynamic)presentations).Open(source, ReadOnly: true, Untitled: true, WithWindow: false);
            progress?.Report(0.35); token.ThrowIfCancellationRequested(); ((dynamic)presentation).SaveAs(output, format); progress?.Report(0.9);
        }
        finally
        {
            try { if (presentation is not null) ((dynamic)presentation).Close(); } catch { }
            try { if (app is not null) ((dynamic)app).Quit(); } catch { }
            Release(presentation); Release(presentations); Release(app);
        }
    }

    private static void ExportExcel(string source, string output, bool minimumSize, IProgress<double>? progress, CancellationToken token)
    {
        object? app = null, workbook = null, workbooks = null;
        try
        {
            app = Activator.CreateInstance(Type.GetTypeFromProgID("Excel.Application") ?? throw new InvalidOperationException("Microsoft Excel is not installed."));
            dynamic excel = app ?? throw new InvalidOperationException("Microsoft Excel could not be started."); excel.Visible = false; excel.DisplayAlerts = false; excel.AutomationSecurity = 3; workbooks = excel.Workbooks;
            workbook = ((dynamic)workbooks).Open(source, UpdateLinks: 0, ReadOnly: true, IgnoreReadOnlyRecommended: true, AddToMru: false);
            progress?.Report(0.35); token.ThrowIfCancellationRequested();
            ((dynamic)workbook).ExportAsFixedFormat(Type: 0, Filename: output, Quality: minimumSize ? 1 : 0, IncludeDocProperties: true, IgnorePrintAreas: false, OpenAfterPublish: false); progress?.Report(0.9);
        }
        finally
        {
            try { if (workbook is not null) ((dynamic)workbook).Close(SaveChanges: false); } catch { }
            try { if (app is not null) ((dynamic)app).Quit(); } catch { }
            Release(workbook); Release(workbooks); Release(app);
        }
    }

    private async Task<ConversionResult> ConvertWithLibreOfficeAsync(string source, ConversionOptions options, IProgress<double>? progress, CancellationToken token)
    {
        var original = new FileInfo(source).Length; var capabilities = _capabilities.Detect();
        if (capabilities.LibreOfficePath is null) return new(source, null, original, 0, ConversionStatus.Failed, "LibreOffice was not found.");
        var extension = options.OutputExtension.TrimStart('.');
        var filter = options.TargetFormat switch { "docx-txt" => "txt:Text", "docx-html" => "html:HTML", _ => extension };
        var temporaryDirectory = Path.Combine(Path.GetTempPath(), "FileFlow", Guid.NewGuid().ToString("N")); Directory.CreateDirectory(temporaryDirectory);
        var profileDirectory = Path.Combine(temporaryDirectory, "profile"); Directory.CreateDirectory(profileDirectory);
        try
        {
            var start = new ProcessStartInfo(capabilities.LibreOfficePath) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardError = true, RedirectStandardOutput = true };
            start.ArgumentList.Add($"-env:UserInstallation={new Uri(profileDirectory).AbsoluteUri}");
            start.ArgumentList.Add("--headless"); start.ArgumentList.Add("--nologo"); start.ArgumentList.Add("--nodefault"); start.ArgumentList.Add("--nolockcheck");
            start.ArgumentList.Add("--convert-to"); start.ArgumentList.Add(filter); start.ArgumentList.Add("--outdir"); start.ArgumentList.Add(temporaryDirectory); start.ArgumentList.Add(source);
            using var process = Process.Start(start) ?? throw new InvalidOperationException("LibreOffice could not be started."); progress?.Report(0.25);
            await process.WaitForExitAsync(token); if (process.ExitCode != 0) throw new InvalidOperationException("LibreOffice could not convert this file. It may be corrupted, locked, password-protected, or use an unsupported format.");
            var produced = Directory.EnumerateFiles(temporaryDirectory).FirstOrDefault(p => Path.GetExtension(p).Equals(options.OutputExtension, StringComparison.OrdinalIgnoreCase)) ?? throw new InvalidOperationException("LibreOffice did not produce the expected output file.");
            var final = options.SingleOutputPath ?? OutputPathService.GetUniquePath(options.OutputFolder, OutputPathService.GetConvertedBaseName(source), options.OutputExtension);
            File.Move(produced, final, false); progress?.Report(1); return new(source, final, original, new FileInfo(final).Length, ConversionStatus.Completed);
        }
        catch (OperationCanceledException) { return new(source, null, original, 0, ConversionStatus.Cancelled); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidOperationException) { return new(source, null, original, 0, ConversionStatus.Failed, FriendlyMessage(ex)); }
        finally { try { Directory.Delete(temporaryDirectory, true); } catch { } }
    }

    private static string MoveToUniqueDirectory(string source, string parent, string name)
    {
        for (var index = 1; index < 10_000; index++)
        {
            var candidate = Path.Combine(parent, index == 1 ? name : $"{name} ({index})");
            try { Directory.Move(source, candidate); return candidate; }
            catch (IOException) when (Directory.Exists(candidate) || File.Exists(candidate)) { }
        }
        throw new IOException("Could not create a unique output folder.");
    }
    private static long TryGetDirectorySize(string path)
    {
        try { return Directory.EnumerateFiles(path, "*", SearchOption.AllDirectories).Sum(file => new FileInfo(file).Length); }
        catch (IOException) { return 0; }
        catch (UnauthorizedAccessException) { return 0; }
    }
    private static string FriendlyMessage(Exception ex) => ex is COMException
        ? "The Office engine could not open or export this file. Check that it is not corrupted, locked, password-protected, or awaiting an Office dialog."
        : ex.Message;
    private static void Release(object? value) { if (value is not null && Marshal.IsComObject(value)) try { Marshal.FinalReleaseComObject(value); } catch { } }
}
