using System.IO;

namespace FileFlow.Services;

public enum OfficeEngineKind { None, MicrosoftOffice, LibreOffice }
public sealed record OfficeCapabilities(bool Word, bool PowerPoint, bool Excel, string? LibreOfficePath)
{
    public bool HasLibreOffice => LibreOfficePath is not null;
    public string Summary => $"Microsoft Word: {(Word ? "available" : "not found")}\nMicrosoft PowerPoint: {(PowerPoint ? "available" : "not found")}\nMicrosoft Excel: {(Excel ? "available" : "not found")}\nLibreOffice: {(HasLibreOffice ? "available" : "not found")}";
}

public sealed class OfficeCapabilityService
{
    private static readonly Lazy<OfficeCapabilities> Cached = new(DetectCore);
    public OfficeCapabilities Detect() => Cached.Value;

    public bool IsOfficeAction(string id) => id is "word-pdf" or "ppt-pdf" or "ppt-png" or "ppt-jpg" or "excel-pdf" or "docx-txt" or "docx-html" or "pdf-docx";

    public (bool Available, OfficeEngineKind Engine, string Message) Resolve(string action, string preference)
    {
        var capabilities = Detect();
        var microsoftAvailable = action switch
        {
            "word-pdf" or "docx-txt" or "docx-html" => capabilities.Word,
            "pdf-docx" => false,
            "ppt-pdf" or "ppt-png" or "ppt-jpg" => capabilities.PowerPoint,
            "excel-pdf" => capabilities.Excel,
            _ => false
        };
        var libreAvailable = capabilities.HasLibreOffice && action is not ("ppt-png" or "ppt-jpg" or "pdf-docx");
        if (preference == "MicrosoftOffice" && microsoftAvailable) return (true, OfficeEngineKind.MicrosoftOffice, "Microsoft Office will preserve native layout using the installed desktop application.");
        if (preference == "LibreOffice" && libreAvailable) return (true, OfficeEngineKind.LibreOffice, "LibreOffice will perform this conversion offline in headless mode.");
        if (preference == "Auto")
        {
            if (microsoftAvailable) return (true, OfficeEngineKind.MicrosoftOffice, "Microsoft Office detected. The desktop engine starts only for this conversion.");
            if (libreAvailable) return (true, OfficeEngineKind.LibreOffice, "LibreOffice detected. The headless engine starts only for this conversion.");
        }
        var requirement = action switch
        {
            "ppt-png" or "ppt-jpg" => "Install Microsoft PowerPoint to export slides as images.",
            "pdf-docx" => "No reliable unattended PDF-to-DOCX engine is available. Microsoft Word PDF reflow can require an interactive confirmation and is intentionally not automated; install a supported local conversion engine when one becomes available.",
            _ => "Install Microsoft Office or LibreOffice, then restart FileFlow. LibreOffice can be installed normally or placed in a portable folder configured through PATH."
        };
        return (false, OfficeEngineKind.None, requirement);
    }

    private static OfficeCapabilities DetectCore()
    {
        static bool HasProgId(string id) { try { return Type.GetTypeFromProgID(id) is not null; } catch { return false; } }
        string[] paths = [@"C:\Program Files\LibreOffice\program\soffice.exe", @"C:\Program Files (x86)\LibreOffice\program\soffice.exe"];
        var fromPath = Environment.GetEnvironmentVariable("PATH")?.Split(Path.PathSeparator).Select(p => Path.Combine(p, "soffice.exe")).FirstOrDefault(File.Exists);
        var libre = paths.FirstOrDefault(File.Exists) ?? fromPath;
        return new(HasProgId("Word.Application"), HasProgId("PowerPoint.Application"), HasProgId("Excel.Application"), libre);
    }
}
