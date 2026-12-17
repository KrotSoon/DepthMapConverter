using System.Globalization;
using System.Text;
using DepthMap.Core.Geometry;

namespace DepthMap.Formats.Ply;

// Экспорт модели в формат PLY (Polygon File Format, Stanford), способ записи ASCII
public sealed class PlyExporter : IMeshExporter
{
    private static readonly CultureInfo Invariant = CultureInfo.InvariantCulture;

    public PlyExporter(bool includeNormals = true) => IncludeNormals = includeNormals;

    public bool IncludeNormals { get; }

    public string FormatName => "PLY (ASCII)";

    public string FileExtension => ".ply";

    public void Export(Mesh mesh, Stream stream, IEnumerable<string>? comments = null)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        ArgumentNullException.ThrowIfNull(stream);

        bool writeNormals = IncludeNormals && mesh.HasNormals;
        // Формат записи ASCII: символы вне таблицы ASCII (например, кириллица в комментариях)
        // заменяются на '?', чтобы файл читался любым редактором.
        using var writer = new StreamWriter(stream, Encoding.ASCII, bufferSize: 1 << 16, leaveOpen: true)
        {
            NewLine = "\n" // в спецификации PLY строки разделяются LF
        };

        WriteHeader(writer, mesh, writeNormals, comments);
        WriteVertices(writer, mesh, writeNormals);
        WriteFaces(writer, mesh);
    }

    private static void WriteHeader(StreamWriter w, Mesh mesh, bool writeNormals, IEnumerable<string>? comments)
    {
        w.WriteLine("ply");
        w.WriteLine("format ascii 1.0");
        w.WriteLine("comment Created by DepthMapConverter");
        if (comments is not null)
        {
            foreach (string comment in comments)
                w.WriteLine("comment " + Sanitize(comment));
        }

        w.WriteLine($"element vertex {mesh.Vertices.Count}");
        w.WriteLine("property double x");
        w.WriteLine("property double y");
        w.WriteLine("property double z");
        if (writeNormals)
        {
            w.WriteLine("property double nx");
            w.WriteLine("property double ny");
            w.WriteLine("property double nz");
        }

        w.WriteLine($"element face {mesh.Polygons.Count}");
        w.WriteLine("property list uchar int vertex_indices");
        w.WriteLine("end_header");
    }

    private static void WriteVertices(StreamWriter w, Mesh mesh, bool writeNormals)
    {
        var line = new StringBuilder(128);
        for (int i = 0; i < mesh.Vertices.Count; i++)
        {
            Point3D p = mesh.Vertices[i];
            line.Clear();
            Append(line, p.X).Append(' ');
            Append(line, p.Y).Append(' ');
            Append(line, p.Z);
            if (writeNormals)
            {
                Vector3D n = mesh.VertexNormals![i];
                line.Append(' ');
                Append(line, n.X).Append(' ');
                Append(line, n.Y).Append(' ');
                Append(line, n.Z);
            }
            w.WriteLine(line);
        }
    }

    private static void WriteFaces(StreamWriter w, Mesh mesh)
    {
        var line = new StringBuilder(64);
        foreach (Polygon polygon in mesh.Polygons)
        {
            if (polygon.VertexCount > byte.MaxValue)
                throw new InvalidOperationException("Формат PLY с типом uchar допускает не более 255 вершин в грани.");

            line.Clear();
            line.Append(polygon.VertexCount.ToString(Invariant));
            foreach (int index in polygon.VertexIndices)
                line.Append(' ').Append(index.ToString(Invariant));
            w.WriteLine(line);
        }
    }

    private static StringBuilder Append(StringBuilder sb, double value) => sb.Append(value.ToString("R", Invariant));

    private static string Sanitize(string comment) => comment.Replace('\r', ' ').Replace('\n', ' ');
}
