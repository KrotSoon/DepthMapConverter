using System.Text;
using DepthMap.Core.Geometry;

namespace DepthMap.Formats;

public sealed class ObjExporter : IMeshExporter
{
    public string FormatName => "OBJ (ASCII)";
    public string FileExtension => ".obj";

    public void Export(Mesh mesh, Stream stream, IEnumerable<string>? comments = null)
    {
        using var writer = new StreamWriter(stream, Encoding.ASCII, leaveOpen: true);
        foreach (var vertex in mesh.Vertices)
            writer.WriteLine(FormattableString.Invariant($"v {vertex.X:R} {vertex.Y:R} {vertex.Z:R}"));
        if (mesh.VertexNormals is { } normals)
            foreach (var normal in normals)
                writer.WriteLine(FormattableString.Invariant($"vn {normal.X:R} {normal.Y:R} {normal.Z:R}"));
        foreach (var polygon in mesh.Polygons)
        {
            writer.Write("f");
            foreach (int index in polygon.VertexIndices)
            {
                string number = (index + 1).ToString(System.Globalization.CultureInfo.InvariantCulture);
                writer.Write(mesh.HasNormals ? $" {number}//{number}" : $" {number}");
            }
            writer.WriteLine();
        }
    }
}
