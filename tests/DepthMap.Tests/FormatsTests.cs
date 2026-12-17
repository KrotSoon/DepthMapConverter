using System.Text;
using DepthMap.Core.Geometry;
using DepthMap.Core.Maps;
using DepthMap.Formats.Ply;
using DepthMap.Input;
using DepthMap.Processing.Meshing;
using DepthMap.Processing.Normals;
using DepthMap.Processing.Projection;

namespace DepthMap.Tests;

public class FormatsTests
{
    private static string ExportToString(Mesh mesh, bool normals = true)
    {
        using var stream = new MemoryStream();
        new PlyExporter(normals).Export(mesh, stream, ["Source: test"]);
        return Encoding.UTF8.GetString(stream.ToArray());
    }

    private static Mesh SampleMesh()
    {
        var mesh = new Mesh();
        mesh.AddVertex(new Point3D(0.1, 0.2, -266.88463519158936));
        mesh.AddVertex(new Point3D(1.0 / 3.0, 0, -300));
        mesh.AddVertex(new Point3D(0, Math.PI, -374.834033321356));
        mesh.AddTriangle(0, 1, 2);
        return mesh;
    }

    [Fact]
    public void Header_FollowsPlySpecification()
    {
        Mesh mesh = SampleMesh();
        NormalCalculator.Apply(mesh);
        string[] lines = ExportToString(mesh).Split('\n');

        Assert.Equal("ply", lines[0]);
        Assert.Equal("format ascii 1.0", lines[1]);
        Assert.Contains("comment Source: test", lines);
        Assert.Contains("element vertex 3", lines);
        Assert.Contains("property double x", lines);
        Assert.Contains("property double nz", lines);
        Assert.Contains("element face 1", lines);
        Assert.Contains("property list uchar int vertex_indices", lines);
        Assert.Contains("3 0 1 2", lines);
    }

    [Fact]
    public void ExportThenImport_PreservesDoublesBitForBit()
    {
        Mesh original = SampleMesh();
        NormalCalculator.Apply(original);

        Mesh restored = PlyImporter.Read(new StringReader(ExportToString(original)));

        Assert.Equal(original.Vertices, restored.Vertices);
        Assert.Equal(original.VertexNormals, restored.VertexNormals);
        Assert.Equal(original.Polygons[0].VertexIndices, restored.Polygons[0].VertexIndices);
    }

    [Fact]
    public void ExportWithoutNormals_OmitsNormalProperties()
    {
        Mesh mesh = SampleMesh();
        NormalCalculator.Apply(mesh);
        string text = ExportToString(mesh, normals: false);
        Assert.DoesNotContain("property double nx", text);
        Assert.False(PlyImporter.Read(new StringReader(text)).HasNormals);
    }

    [Fact]
    public void Importer_RejectsBinaryPly()
    {
        const string text = "ply\nformat binary_little_endian 1.0\nend_header\n";
        Assert.Throws<InvalidDataException>(() => PlyImporter.Read(new StringReader(text)));
    }

    [Fact]
    public void Variant8_FullPipelineRoundTrip()
    {
        DepthMapData map = new DatFileSource(TestData.Find("DepthMap_8.dat")).Load();
        Mesh mesh = new MeshBuilder(new OrthographicProjection()).Build(map);
        NormalCalculator.Apply(mesh);

        Mesh restored = PlyImporter.Read(new StringReader(ExportToString(mesh)));

        Assert.Equal(mesh.Vertices.Count, restored.Vertices.Count);
        Assert.Equal(mesh.Polygons.Count, restored.Polygons.Count);
        Assert.Equal(mesh.Vertices, restored.Vertices);

        // Глубина каждой вершины совпадает с исходным значением в карте без потерь.
        var depths = new HashSet<double>();
        foreach (double v in map.Values) if (v != 0) depths.Add(-v);
        Assert.All(restored.Vertices, p => Assert.Contains(p.Z, depths));
    }
}
