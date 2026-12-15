using System.IO;

namespace FileFlow.Models;

public sealed record DropZoneDefinition(string Id, string Label, string Glyph, string OutputExtension, string[] Extensions)
{
    public static IReadOnlyList<DropZoneDefinition> Defaults { get; } =
    [
        new("png", "Convert to PNG", "▧", ".png", [".jpg", ".jpeg", ".webp", ".bmp", ".tif", ".tiff"]),
        new("jpg", "Convert to JPG", "▤", ".jpg", [".png", ".webp", ".bmp", ".tif", ".tiff"]),
        new("webp", "Convert to WEBP", "◈", ".webp", [".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff"]),
        new("zip", "Compress to ZIP", "◇", ".zip", [".*"]),
        new("office-pdf", "Office & PDF", "O", "", [".docx", ".doc", ".pptx", ".ppt", ".xlsx", ".xls", ".pdf", ".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff"]),
        new("video", "Convert Video", "▶", ".mp4", [".mp4", ".mov", ".mkv", ".webm"]),
        new("audio", "Convert Audio", "♫", ".mp3", [".mp3", ".wav", ".flac", ".m4a"])
    ];

    public static IReadOnlyList<DropZoneDefinition> DocumentActions { get; } =
    [
        new("pdf", "Images to PDF", "▣", ".pdf", [".png", ".jpg", ".jpeg", ".bmp", ".tif", ".tiff"]),
        new("word-pdf", "Word to PDF", "W", ".pdf", [".docx", ".doc"]),
        new("ppt-pdf", "PowerPoint to PDF", "P", ".pdf", [".pptx", ".ppt"]),
        new("ppt-png", "Slides to PNG", "▦", ".png", [".pptx", ".ppt"]),
        new("ppt-jpg", "Slides to JPG", "▥", ".jpg", [".pptx", ".ppt"]),
        new("excel-pdf", "Excel to PDF", "X", ".pdf", [".xlsx", ".xls"]),
        new("docx-txt", "Word to Text", "T", ".txt", [".docx"]),
        new("docx-html", "Word to HTML", "H", ".html", [".docx"]),
        new("pdf-docx", "PDF to Editable Word", "D", ".docx", [".pdf"]),
        new("merge-pdf", "Merge PDFs", "⊞", ".pdf", [".pdf"])
    ];

    public static IReadOnlyList<DropZoneDefinition> GetCompatibleDocumentActions(IEnumerable<string> paths)
    {
        var items = paths.ToArray();
        var extensions = items.Select(Path.GetExtension).ToArray();
        return DocumentActions
            .Where(action => extensions.All(extension => action.Extensions.Contains(extension, StringComparer.OrdinalIgnoreCase)))
            .Where(action => action.Id != "merge-pdf" || items.Length > 1)
            .ToList();
    }
}
