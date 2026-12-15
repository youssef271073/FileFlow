using FileFlow.Models;
using System.IO;

namespace FileFlow.ViewModels;

public sealed class DropZoneViewModel(DropZoneDefinition definition) : ObservableObject
{
    private bool _isDragOver;
    private string _status = "Drop files here";
    public DropZoneDefinition Definition { get; } = definition;
    public string Label => Definition.Label;
    public string Glyph => Definition.Glyph;
    public bool IsDragOver { get => _isDragOver; set => Set(ref _isDragOver, value); }
    public string Status { get => _status; set => Set(ref _status, value); }

    public bool Accepts(IEnumerable<string> paths)
    {
        var list = paths.ToArray();
        return list.Length > 0 && list.All(p => File.Exists(p) &&
            (Definition.Extensions.Contains(".*") || Definition.Extensions.Contains(Path.GetExtension(p), StringComparer.OrdinalIgnoreCase)));
    }
}
