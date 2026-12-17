using DepthMap.Core.Geometry;

namespace DepthMap.App;

// Сравнение двух полигональных моделей
public sealed record MeshComparison(
    int VertexCountA, int VertexCountB,
    int PolygonCountA, int PolygonCountB,
    int IdenticalVertices, double MaxDeviation, int IdenticalPolygons)
{
    public bool IsExactMatch =>
        VertexCountA == VertexCountB && PolygonCountA == PolygonCountB &&
        IdenticalVertices == VertexCountA && IdenticalPolygons == PolygonCountA;

    public static MeshComparison Compare(Mesh a, Mesh b)
    {
        ArgumentNullException.ThrowIfNull(a);
        ArgumentNullException.ThrowIfNull(b);

        int n = Math.Min(a.Vertices.Count, b.Vertices.Count);
        int identical = 0;
        double maxDev = 0;
        for (int i = 0; i < n; i++)
        {
            Point3D p = a.Vertices[i], q = b.Vertices[i];
            if (p == q) identical++;
            maxDev = Math.Max(maxDev, Math.Max(Math.Abs(p.X - q.X), Math.Max(Math.Abs(p.Y - q.Y), Math.Abs(p.Z - q.Z))));
        }

        int m = Math.Min(a.Polygons.Count, b.Polygons.Count);
        int samePolygons = 0;
        for (int i = 0; i < m; i++)
            if (a.Polygons[i].VertexIndices.SequenceEqual(b.Polygons[i].VertexIndices)) samePolygons++;

        return new MeshComparison(a.Vertices.Count, b.Vertices.Count, a.Polygons.Count, b.Polygons.Count,
            identical, maxDev, samePolygons);
    }
}
