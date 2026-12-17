using DepthMap.Core.Geometry;

namespace DepthMap.Processing.Normals;

// Расчёт нормалей полигональной модели
public static class NormalCalculator
{
    public static Vector3D FaceNormalRaw(Mesh mesh, Polygon polygon)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        ArgumentNullException.ThrowIfNull(polygon);

        IReadOnlyList<int> idx = polygon.VertexIndices;
        if (polygon.IsTriangle)
        {
            Point3D p1 = mesh.Vertices[idx[0]], p2 = mesh.Vertices[idx[1]], p3 = mesh.Vertices[idx[2]];
            return Vector3D.Cross(p2 - p1, p3 - p1);
        }

        double nx = 0, ny = 0, nz = 0;
        for (int i = 0; i < idx.Count; i++)
        {
            Point3D cur = mesh.Vertices[idx[i]];
            Point3D next = mesh.Vertices[idx[(i + 1) % idx.Count]];
            nx += (cur.Y - next.Y) * (cur.Z + next.Z);
            ny += (cur.Z - next.Z) * (cur.X + next.X);
            nz += (cur.X - next.X) * (cur.Y + next.Y);
        }
        return new Vector3D(nx, ny, nz);
    }

    public static Vector3D FaceNormal(Mesh mesh, Polygon polygon) => FaceNormalRaw(mesh, polygon).Normalized();

    public static Vector3D[] ComputeVertexNormals(Mesh mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        var sums = new Vector3D[mesh.Vertices.Count];

        foreach (Polygon polygon in mesh.Polygons)
        {
            Vector3D n = FaceNormalRaw(mesh, polygon);
            foreach (int i in polygon.VertexIndices)
                sums[i] += n;
        }

        for (int i = 0; i < sums.Length; i++)
            sums[i] = sums[i].Normalized();
        return sums;
    }

    public static void Apply(Mesh mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        mesh.SetVertexNormals(ComputeVertexNormals(mesh));
    }
}
