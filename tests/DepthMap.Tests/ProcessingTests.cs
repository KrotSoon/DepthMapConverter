using DepthMap.Core.Geometry;
using DepthMap.Core.Maps;
using DepthMap.Input;
using DepthMap.Processing.Meshing;
using DepthMap.Processing.Normals;
using DepthMap.Processing.Projection;

namespace DepthMap.Tests;

public class ProcessingTests
{
    private static Mesh Build(DepthMapData map, MeshBuilderOptions? options = null) =>
        new MeshBuilder(new OrthographicProjection(), options).Build(map);

    [Fact]
    public void FlatMap_GivesTwoTrianglesPerCell_FacingViewer()
    {
        var map = new DepthMapData(3, 3, [5, 5, 5, 5, 5, 5, 5, 5, 5]);
        Mesh mesh = Build(map);

        Assert.Equal(9, mesh.Vertices.Count);
        Assert.Equal(8, mesh.Polygons.Count);           // 2×2 ячейки × 2 треугольника
        Assert.All(mesh.Polygons, p => Assert.True(p.IsTriangle));

        foreach (Polygon p in mesh.Polygons)
        {
            Vector3D n = NormalCalculator.FaceNormal(mesh, p);
            Assert.Equal(new Vector3D(0, 0, 1), n);       // против часовой стрелки → к наблюдателю
        }
    }

    [Fact]
    public void OrthographicProjection_CentersMapAndNegatesDepth()
    {
        var projection = new OrthographicProjection();
        Point3D p = projection.Project(row: 0, column: 0, depth: 300, height: 3, width: 5);
        Assert.Equal(new Point3D(-2, 1, -300), p);
    }

    [Fact]
    public void PinholeProjection_ScalesWithDepth()
    {
        var projection = new PinholeProjection(focalX: 100, focalY: 100, centerX: 0, centerY: 0);
        Point3D p = projection.Project(row: 0, column: 10, depth: 200, height: 1, width: 11);
        Assert.Equal(new Point3D(20, 0, -200), p);       // X = (u − cx)·Z / f
    }

    [Fact]
    public void BackgroundSamples_AreNotPartOfMesh()
    {
        // Одна строка фона сверху: строятся только нижние ячейки.
        var map = new DepthMapData(3, 3, [0, 0, 0, 7, 7, 7, 7, 7, 7]);
        Mesh mesh = Build(map);

        Assert.Equal(6, mesh.Vertices.Count);
        Assert.Equal(4, mesh.Polygons.Count);
        Assert.All(mesh.Vertices, v => Assert.Equal(-7, v.Z));
    }

    [Fact]
    public void PartialCell_GivesSingleTriangle_OrNothingWhenDisabled()
    {
        var map = new DepthMapData(2, 2, [0, 4, 4, 4]);
        Assert.Single(Build(map).Polygons);
        Assert.Empty(Build(map, new MeshBuilderOptions { FillPartialCells = false }).Polygons);
    }

    [Fact]
    public void DepthJumpFilter_RemovesTrianglesAcrossEdges()
    {
        var map = new DepthMapData(2, 3, [10, 10, 50, 10, 10, 50]);
        Assert.Equal(4, Build(map).Polygons.Count);
        Assert.Equal(2, Build(map, new MeshBuilderOptions { MaxDepthJump = 5 }).Polygons.Count);
    }

    [Fact]
    public void IsolatedSamples_DoNotCreateVertices()
    {
        var map = new DepthMapData(3, 3, [9, 0, 0, 0, 0, 0, 0, 0, 9]);
        Mesh mesh = Build(map);
        Assert.Empty(mesh.Vertices);
        Assert.Empty(mesh.Polygons);
    }

    [Fact]
    public void FaceNormal_MatchesLectureFormula()
    {
        var mesh = new Mesh();
        mesh.AddVertex(new Point3D(0, 0, 0));
        mesh.AddVertex(new Point3D(2, 0, 0));
        mesh.AddVertex(new Point3D(0, 3, 0));
        mesh.AddTriangle(0, 1, 2);

        Vector3D raw = NormalCalculator.FaceNormalRaw(mesh, mesh.Polygons[0]);
        Assert.Equal(new Vector3D(0, 0, 6), raw);        // длина = удвоенная площадь
    }

    [Fact]
    public void SphereVertexNormals_PointAwayFromCenter()
    {
        const double radius = 60, centerDepth = 300;
        DepthMapData map = new SphereSource(121, 121, radius, centerDepth).Load();
        Mesh mesh = Build(map);
        NormalCalculator.Apply(mesh);

        var center = new Point3D(0, 0, -centerDepth);
        int checkedCount = 0;
        for (int i = 0; i < mesh.Vertices.Count; i++)
        {
            Point3D v = mesh.Vertices[i];
            Vector3D radial = (v - center).Normalized();
            if (radial.Z < 0.5) continue;               // край сферы аппроксимирован грубо
            double cos = Vector3D.Dot(radial, mesh.VertexNormals![i]);
            Assert.True(cos > 0.99, $"Нормаль вершины {i} отклонена: cos = {cos}");
            checkedCount++;
        }
        Assert.True(checkedCount > 1000);
    }

    [Fact]
    public void Variant8File_BuildsNonEmptyMesh()
    {
        DepthMapData map = new DatFileSource(TestData.Find("DepthMap_8.dat")).Load();
        Mesh mesh = Build(map);
        NormalCalculator.Apply(mesh);

        Assert.InRange(mesh.Vertices.Count, 1, map.GetStatistics().ObjectSamples);
        Assert.True(mesh.Polygons.Count > mesh.Vertices.Count);
        Assert.All(mesh.VertexNormals!, n => Assert.True(Math.Abs(n.Length - 1) < 1e-9 || n == Vector3D.Zero));
    }
}
