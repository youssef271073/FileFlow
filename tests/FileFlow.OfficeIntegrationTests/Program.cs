using FileFlow.Models;
using FileFlow.Services;
using System.IO;
using System.Runtime.InteropServices;

var failures = new List<string>();
void Check(bool condition, string name) { Console.WriteLine($"{(condition ? "PASS" : "FAIL")} {name}"); if (!condition) failures.Add(name); }
var capabilities = new OfficeCapabilityService().Detect();
Console.WriteLine(capabilities.Summary);
if (!capabilities.Word || !capabilities.PowerPoint || !capabilities.Excel)
{
    Console.WriteLine("SKIP Microsoft Office integration fixtures require Word, PowerPoint, and Excel."); return 0;
}

var root = Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "Samples", "Office"));
var output = Path.Combine(root, "Converted"); Directory.CreateDirectory(root); Directory.CreateDirectory(output);
var docx = Path.Combine(root, "FileFlow-Word-Sample.docx"); var doc = Path.Combine(root, "FileFlow-Word-Sample.doc");
var pptx = Path.Combine(root, "FileFlow-PowerPoint-Sample.pptx"); var ppt = Path.Combine(root, "FileFlow-PowerPoint-Sample.ppt");
var xlsx = Path.Combine(root, "FileFlow-Excel-Sample.xlsx"); var xls = Path.Combine(root, "FileFlow-Excel-Sample.xls");

if (!new[] { docx, doc, pptx, ppt, xlsx, xls }.All(File.Exists))
{
    CreateWordSamples(docx, doc); CreatePowerPointSamples(pptx, ppt); CreateExcelSamples(xlsx, xls);
}
else Console.WriteLine("Reusing previously generated real Office samples.");
Check(File.Exists(docx) && File.Exists(doc), "created actual DOCX and DOC samples");
Check(File.Exists(pptx) && File.Exists(ppt), "created actual PPTX and PPT samples");
Check(File.Exists(xlsx) && File.Exists(xls), "created actual XLSX and XLS samples");

var service = new OfficeConversionService();
async Task<ConversionResult> Convert(string source, string action, string extension)
{
    var options = new ConversionOptions { SourcePaths = [source], TargetFormat = action, OutputExtension = extension, OutputFolder = output, EnginePreference = "MicrosoftOffice" };
    return await service.ConvertAsync(source, options, null, CancellationToken.None);
}

var wordPdf = await Convert(docx, "word-pdf", ".pdf"); CheckPdf(wordPdf, "DOCX to PDF");
CheckPdf(await Convert(doc, "word-pdf", ".pdf"), "DOC to PDF");
var text = await Convert(docx, "docx-txt", ".txt"); Check(text.Status == ConversionStatus.Completed && File.ReadAllText(text.OutputPath!).Contains("FileFlow"), "DOCX to TXT");
var html = await Convert(docx, "docx-html", ".html"); Check(html.Status == ConversionStatus.Completed && File.ReadAllText(html.OutputPath!).Contains("FileFlow"), "DOCX to HTML");
CheckPdf(await Convert(pptx, "ppt-pdf", ".pdf"), "PPTX to PDF"); CheckPdf(await Convert(ppt, "ppt-pdf", ".pdf"), "PPT to PDF");
var png = await Convert(pptx, "ppt-png", ".png"); Check(HasExportedImage(png, IsPng), "PowerPoint slides to PNG");
var jpg = await Convert(pptx, "ppt-jpg", ".jpg"); Check(HasExportedImage(jpg, IsJpeg), "PowerPoint slides to JPG");
CheckPdf(await Convert(xlsx, "excel-pdf", ".pdf"), "XLSX to PDF"); CheckPdf(await Convert(xls, "excel-pdf", ".pdf"), "XLS to PDF");
var pdfDocxCapability = new OfficeCapabilityService().Resolve("pdf-docx", "Auto");
Check(!pdfDocxCapability.Available && pdfDocxCapability.Message.Contains("No reliable unattended", StringComparison.Ordinal), "PDF to DOCX is safely disabled without a reliable unattended engine");

Console.WriteLine(failures.Count == 0 ? "All Office integration tests passed." : $"{failures.Count} Office integration test(s) failed.");
return failures.Count == 0 ? 0 : 1;

void CheckPdf(ConversionResult result, string name) => Check(result.Status == ConversionStatus.Completed && result.OutputPath is not null && File.ReadAllBytes(result.OutputPath).Take(5).SequenceEqual("%PDF-"u8.ToArray()), name);
bool IsPng(string path) => File.ReadAllBytes(path).Take(8).SequenceEqual(new byte[] { 137, 80, 78, 71, 13, 10, 26, 10 });
bool IsJpeg(string path) { var b = File.ReadAllBytes(path); return b.Length > 3 && b[0] == 0xFF && b[1] == 0xD8; }
bool HasExportedImage(ConversionResult result, Func<string, bool> validator)
{
    if (result.Status != ConversionStatus.Completed || result.OutputPath is null || !Directory.Exists(result.OutputPath))
    {
        Console.WriteLine($"  image export status={result.Status}, output={result.OutputPath ?? "<none>"}, error={result.Error ?? "<none>"}");
        return false;
    }
    var files = Directory.EnumerateFiles(result.OutputPath, "*", SearchOption.AllDirectories).ToArray();
    var valid = files.Any(validator);
    if (!valid) Console.WriteLine($"  no valid image signature in: {string.Join(", ", files.Select(Path.GetFileName))}");
    return valid;
}

void CreateWordSamples(string modern, string legacy)
{
    object? app = null, documents = null, document = null, table = null;
    try
    {
        app = Activator.CreateInstance(Type.GetTypeFromProgID("Word.Application")!); dynamic word = app!; word.Visible = false; word.DisplayAlerts = 0; word.AutomationSecurity = 3; documents = word.Documents; document = ((dynamic)documents).Add(); dynamic d = document;
        d.Content.Text = "FileFlow Office Conversion Sample\rA real Word document used to verify local conversion fidelity.\r\rQuarterly summary\r";
        dynamic range = d.Range(d.Content.End - 1, d.Content.End - 1); table = d.Tables.Add(range, 4, 3); dynamic t = table;
        string[,] values = { { "Quarter", "Documents", "Success rate" }, { "Q1", "120", "98%" }, { "Q2", "145", "99%" }, { "Q3", "162", "99%" } };
        for (var row = 1; row <= 4; row++) for (var col = 1; col <= 3; col++) t.Cell(row, col).Range.Text = values[row - 1, col - 1];
        t.Rows[1].Range.Bold = 1; t.Borders.Enable = 1; d.SaveAs2(FileName: modern, FileFormat: 16, AddToRecentFiles: false); d.SaveAs2(FileName: legacy, FileFormat: 0, AddToRecentFiles: false);
    }
    finally { try { if (document is not null) ((dynamic)document).Close(false); } catch { } try { if (app is not null) ((dynamic)app).Quit(false); } catch { } Release(table); Release(document); Release(documents); Release(app); }
}
void CreatePowerPointSamples(string modern, string legacy)
{
    object? app = null, presentations = null, presentation = null, slide1 = null, slide2 = null;
    try
    {
        app = Activator.CreateInstance(Type.GetTypeFromProgID("PowerPoint.Application")!); dynamic powerPoint = app!; powerPoint.DisplayAlerts = 1; powerPoint.AutomationSecurity = 3; presentations = powerPoint.Presentations; presentation = ((dynamic)presentations).Add(); dynamic p = presentation;
        slide1 = p.Slides.Add(1, 1); ((dynamic)slide1).Shapes.Title.TextFrame.TextRange.Text = "FileFlow Office Conversion"; ((dynamic)slide1).Shapes.Placeholders[2].TextFrame.TextRange.Text = "PowerPoint layout fidelity sample";
        slide2 = p.Slides.Add(2, 2); ((dynamic)slide2).Shapes.Title.TextFrame.TextRange.Text = "Conversion results"; ((dynamic)slide2).Shapes.Placeholders[2].TextFrame.TextRange.Text = "• Preserved title hierarchy\r• Preserved slide geometry\r• Exported images";
        p.SaveAs(modern, 24); p.SaveAs(legacy, 1);
    }
    finally { try { if (presentation is not null) ((dynamic)presentation).Close(); } catch { } try { if (app is not null) ((dynamic)app).Quit(); } catch { } Release(slide2); Release(slide1); Release(presentation); Release(presentations); Release(app); }
}
void CreateExcelSamples(string modern, string legacy)
{
    object? app = null, workbooks = null, workbook = null, sheet = null;
    try
    {
        app = Activator.CreateInstance(Type.GetTypeFromProgID("Excel.Application")!); dynamic excel = app!; excel.Visible = false; excel.DisplayAlerts = false; excel.AutomationSecurity = 3; workbooks = excel.Workbooks; workbook = ((dynamic)workbooks).Add(); sheet = ((dynamic)workbook).Worksheets[1]; dynamic s = sheet;
        s.Name = "Conversion summary"; s.Range("A1:C1").Value2 = new object[,] { { "Format", "Files", "Status" } }; s.Range("A2:C4").Value2 = new object[,] { { "Word", 12, "Ready" }, { "PowerPoint", 8, "Ready" }, { "Excel", 5, "Ready" } }; s.Range("A1:C1").Font.Bold = true; s.Range("A1:C4").Borders.LineStyle = 1; s.Columns("A:C").AutoFit(); s.PageSetup.FitToPagesWide = 1; s.PageSetup.Zoom = false;
        ((dynamic)workbook).SaveAs(modern, 51); ((dynamic)workbook).SaveAs(legacy, 56);
    }
    finally { try { if (workbook is not null) ((dynamic)workbook).Close(false); } catch { } try { if (app is not null) ((dynamic)app).Quit(); } catch { } Release(sheet); Release(workbook); Release(workbooks); Release(app); }
}
void Release(object? value) { if (value is not null && Marshal.IsComObject(value)) try { Marshal.FinalReleaseComObject(value); } catch { } }
