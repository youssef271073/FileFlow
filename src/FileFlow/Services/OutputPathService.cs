using System.IO;

namespace FileFlow.Services;

public static class OutputPathService
{
    public static string GetUniquePath(string directory, string baseName, string extension)
    {
        Directory.CreateDirectory(directory);
        extension = extension.StartsWith('.') ? extension : "." + extension;
        var path = Path.Combine(directory, baseName + extension);
        for (var index = 2; File.Exists(path); index++)
            path = Path.Combine(directory, $"{baseName} ({index}){extension}");
        return path;
    }

    public static string GetConvertedBaseName(string sourcePath) => Path.GetFileNameWithoutExtension(sourcePath) + " - converted";
}
