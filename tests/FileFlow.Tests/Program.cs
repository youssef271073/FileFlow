using FileFlow.Models;
using FileFlow.Services;
using FileFlow.ViewModels;
using System.IO;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;

var failures = new List<string>();
void Check(bool condition, string name)
{
    if (condition) Console.WriteLine($"PASS {name}");
    else { Console.WriteLine($"FAIL {name}"); failures.Add(name); }
}

var testRoot = Path.Combine(AppContext.BaseDirectory, "test-data");
Directory.CreateDirectory(testRoot);
var png = Path.Combine(testRoot, "sample.png");
var text = Path.Combine(testRoot, "sample.txt");
await File.WriteAllBytesAsync(png, [0x89, 0x50, 0x4E, 0x47]);
await File.WriteAllTextAsync(text, "not an image");

var pngVm = new DropZoneViewModel(DropZoneDefinition.Defaults.Single(x => x.Id == "jpg"));
Check(pngVm.Accepts([png]), "supported extension accepted");
Check(!pngVm.Accepts([text]), "unsupported extension rejected");
Check(!pngVm.Accepts([png, text]), "mixed multi-file drop rejected");
Check(!pngVm.Accepts([Path.Combine(testRoot, "missing.png")]), "missing file rejected");

var zipVm = new DropZoneViewModel(DropZoneDefinition.Defaults.Single(x => x.Id == "zip"));
Check(zipVm.Accepts([png, text]), "ZIP accepts multiple files");

{
    var settingsService = new SettingsService(Path.Combine(testRoot, "settings"));
    var settings = new AppSettings { Theme = "Light", Opacity = 0.75 };
    settings.DropZones["png"] = new DropZoneState { Left = 42, Top = 84 };
    await settingsService.SaveAsync(settings);
    var loaded = await settingsService.LoadAsync();
    Check(loaded.Theme == "Light" && Math.Abs(loaded.Opacity - 0.75) < 0.001, "settings round trip");
    Check(loaded.DropZones["png"].Left == 42, "drop-zone position round trip");
    await File.WriteAllTextAsync(settingsService.SettingsPath, "{invalid json");
    Check((await settingsService.LoadAsync()).Theme == "Dark", "corrupt settings fall back safely");
}

Exception? windowTestError = null;
var windowTest = new Thread(() =>
{
    try
    {
        var application = new System.Windows.Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        ThemeService.Apply("Dark");
        var imageRoot = Path.Combine(testRoot, "conversions"); Directory.CreateDirectory(imageRoot);
        var sourceImage = Path.Combine(imageRoot, "source.png");
        var pixels = new byte[320 * 240 * 4];
        for (var i = 0; i < pixels.Length; i += 4) { pixels[i] = (byte)(i % 251); pixels[i + 1] = (byte)((i / 3) % 241); pixels[i + 2] = 180; pixels[i + 3] = 255; }
        var bitmap = BitmapSource.Create(320, 240, 96, 96, PixelFormats.Bgra32, null, pixels, 320 * 4);
        var pngEncoder = new PngBitmapEncoder(); pngEncoder.Frames.Add(BitmapFrame.Create(bitmap)); using (var output = File.Create(sourceImage)) pngEncoder.Save(output);
        var conversionService = new ImageConversionService();
        foreach (var format in new[] { "png", "jpg", "bmp", "tiff" })
        {
            var options = new ConversionOptions { SourcePaths = [sourceImage], TargetFormat = format, OutputFolder = imageRoot };
            var result = conversionService.ConvertAsync(sourceImage, options, null, CancellationToken.None).GetAwaiter().GetResult();
            Check(result.Status == ConversionStatus.Completed && File.Exists(result.OutputPath), $"working {format.ToUpperInvariant()} conversion");
        }
        var targetOptions = new ConversionOptions { SourcePaths = [sourceImage], TargetFormat = "jpg", OutputFolder = imageRoot, SizeMode = OutputSizeMode.TargetSize, TargetBytes = 30 * 1024, AllowResize = true };
        var targetResult = conversionService.ConvertAsync(sourceImage, targetOptions, null, CancellationToken.None).GetAwaiter().GetResult();
        Check(targetResult.Status == ConversionStatus.Completed && targetResult.FinalBytes <= 30 * 1024, "JPEG target-size optimization");
        var collisionBase = "collision-" + Guid.NewGuid().ToString("N");
        var collision1 = OutputPathService.GetUniquePath(imageRoot, collisionBase, ".jpg"); File.WriteAllText(collision1, "x");
        var collision2 = OutputPathService.GetUniquePath(imageRoot, collisionBase, ".jpg");
        Check(collision1 != collision2 && collision2.EndsWith("(2).jpg"), "safe filename collision handling");
        using var cancelled = new CancellationTokenSource(); cancelled.Cancel();
        var cancelledResult = conversionService.ConvertAsync(sourceImage, targetOptions, null, cancelled.Token).GetAwaiter().GetResult();
        Check(cancelledResult.Status == ConversionStatus.Cancelled, "conversion cancellation");
        Check(DropZoneDefinition.GetCompatibleDocumentActions(["sample.docx"]).Select(a => a.Id).SequenceEqual(["word-pdf", "docx-txt", "docx-html"]), "Word picker shows compatible conversions");
        Check(DropZoneDefinition.GetCompatibleDocumentActions(["sample.pptx"]).Select(a => a.Id).SequenceEqual(["ppt-pdf", "ppt-png", "ppt-jpg"]), "PowerPoint picker shows compatible conversions");
        Check(DropZoneDefinition.GetCompatibleDocumentActions(["one.pdf", "two.pdf"]).Any(a => a.Id == "merge-pdf"), "PDF picker enables merge for multiple PDFs");
        var windowSettings = new AppSettings();
        var manager = new WindowManager(new SettingsService(Path.Combine(testRoot, "window-settings")), windowSettings);
        manager.CreateDropZones();
        Check(manager.DropZones.Count == DropZoneDefinition.Defaults.Count, "all floating zones created");
        Check(manager.DropZones.All(w => w.ShowInTaskbar == false && w.Topmost && w.AllowDrop), "floating window flags configured");
        manager.ShowAll();
        Check(manager.DropZones.All(w => w.IsVisible && !w.IsActive), "zones show without activation");
        manager.DropZones[0].Close();
        Check(!manager.DropZones[0].IsVisible && manager.DropZones[0].State.Enabled, "window close hides without disabling");
        manager.ShowAll();
        Check(manager.DropZones[0].IsVisible, "tray show restores hidden zone");
        var exitRequested = false;
        manager.ExitRequested += () => exitRequested = true;
        var exitButton = (System.Windows.Controls.Button)manager.DropZones[0].FindName("ExitButton");
        exitButton.RaiseEvent(new RoutedEventArgs(System.Windows.Controls.Button.ClickEvent));
        Check(exitRequested, "close-all button requests application exit");
        manager.HideAll();
        Check(manager.DropZones.All(w => !w.IsVisible), "all zones hide together");
        manager.CloseAll();
        Check(manager.DropZones.Count == 0, "application exit closes zones permanently");
        application.Shutdown();
    }
    catch (Exception ex) { windowTestError = ex; }
});
windowTest.SetApartmentState(ApartmentState.STA);
windowTest.Start();
windowTest.Join();
Check(windowTestError is null, $"floating window lifecycle{(windowTestError is null ? "" : $": {windowTestError.Message}")}");

Console.WriteLine(failures.Count == 0 ? "All tests passed." : $"{failures.Count} test(s) failed.");
return failures.Count == 0 ? 0 : 1;
