namespace DepthMap.Core.Geometry;

// Полигональная модель (трёхмерная оболочка)
public sealed class Mesh
{
    private readonly List<Point3D> _vertices;
    private readonly List<Polygon> _polygons;
    private Vector3D[]? _vertexNormals;

    public Mesh(int vertexCapacity = 0, int polygonCapacity = 0)
    {
        _vertices = new List<Point3D>(vertexCapacity);
        _polygons = new List<Polygon>(polygonCapacity);
    }

    public IReadOnlyList<Point3D> Vertices => _vertices;

    public IReadOnlyList<Polygon> Polygons => _polygons;

    public IReadOnlyList<Vector3D>? VertexNormals => _vertexNormals;

    public bool HasNormals => _vertexNormals is not null;

    public int AddVertex(Point3D vertex)
    {
        _vertices.Add(vertex);
        _vertexNormals = null; // нормали устарели
        return _vertices.Count - 1;
    }

    public void AddPolygon(Polygon polygon)
    {
        ArgumentNullException.ThrowIfNull(polygon);
        foreach (int index in polygon.VertexIndices)
        {
            if (index >= _vertices.Count)
                throw new ArgumentOutOfRangeException(nameof(polygon),
                    $"Индекс вершины {index} вне диапазона (вершин: {_vertices.Count}).");
        }
        _polygons.Add(polygon);
    }

    public void AddTriangle(int a, int b, int c) => AddPolygon(new Polygon(a, b, c));

    public void SetVertexNormals(Vector3D[] normals)
    {
        ArgumentNullException.ThrowIfNull(normals);
        if (normals.Length != _vertices.Count)
            throw new ArgumentException(
                $"Количество нормалей ({normals.Length}) не совпадает с количеством вершин ({_vertices.Count}).",
                nameof(normals));
        _vertexNormals = normals;
    }

    public (Point3D Min, Point3D Max) GetBounds()
    {
        if (_vertices.Count == 0)
            throw new InvalidOperationException("Модель не содержит вершин.");

        double minX = double.MaxValue, minY = double.MaxValue, minZ = double.MaxValue;
        double maxX = double.MinValue, maxY = double.MinValue, maxZ = double.MinValue;
        foreach (Point3D p in _vertices)
        {
            minX = Math.Min(minX, p.X); maxX = Math.Max(maxX, p.X);
            minY = Math.Min(minY, p.Y); maxY = Math.Max(maxY, p.Y);
            minZ = Math.Min(minZ, p.Z); maxZ = Math.Max(maxZ, p.Z);
        }
        return (new Point3D(minX, minY, minZ), new Point3D(maxX, maxY, maxZ));
    }
}
