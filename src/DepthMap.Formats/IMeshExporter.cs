using DepthMap.Core.Geometry;

namespace DepthMap.Formats;

// Экспорт полигональной модели в файл определённого формата
public interface IMeshExporter
{
    string FormatName { get; }

    string FileExtension { get; }

    void Export(Mesh mesh, Stream stream, IEnumerable<string>? comments = null);
}

// Методы-расширения для экспортёров
public static class MeshExporterExtensions
{
    public static void ExportToFile(this IMeshExporter exporter, Mesh mesh, string path, IEnumerable<string>? comments = null)
    {
        ArgumentNullException.ThrowIfNull(exporter);
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using FileStream stream = File.Create(path);
        exporter.Export(mesh, stream, comments);
    }
}
