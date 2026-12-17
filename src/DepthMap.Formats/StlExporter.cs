using System.Text;
using DepthMap.Core.Geometry;

namespace DepthMap.Formats;

public sealed class StlExporter : IMeshExporter
{
    public string FormatName => "STL (ASCII)";
    public string FileExtension => ".stl";

    public void Export(Mesh mesh, Stream stream, IEnumerable<string>? comments = null)
    {
        if (mesh.Polygons.Any(polygon => !polygon.IsTriangle))
            throw new InvalidDataException("Для STL требуется треугольная сетка.");

        using var writer = new StreamWriter(stream, Encoding.ASCII, leaveOpen: true);
        writer.WriteLine("solid depthmap");
        foreach (var polygon in mesh.Polygons)
        {
            var indices = polygon.VertexIndices;
            var a = mesh.Vertices[indices[0]];
            var b = mesh.Vertices[indices[1]];
            var c = mesh.Vertices[indices[2]];
            var normal = Vector3D.Cross(b - a, c - a).Normalized();
            writer.WriteLine(FormattableString.Invariant($"  facet normal {normal.X:R} {normal.Y:R} {normal.Z:R}"));
            writer.WriteLine("    outer loop");
            foreach (int index in indices)
            {
                var point = mesh.Vertices[index];
                writer.WriteLine(FormattableString.Invariant($"      vertex {point.X:R} {point.Y:R} {point.Z:R}"));
            }
            writer.WriteLine("    endloop");
            writer.WriteLine("  endfacet");
        }
        writer.WriteLine("endsolid depthmap");
    }
}
