namespace DepthMap.Core.Geometry;

// Полигон (грань) полигональной модели
public sealed class Polygon
{
    private readonly int[] _indices;

    public Polygon(params int[] vertexIndices)
    {
        ArgumentNullException.ThrowIfNull(vertexIndices);
        if (vertexIndices.Length < 3)
            throw new ArgumentException("Полигон должен содержать не менее трёх вершин.", nameof(vertexIndices));
        if (vertexIndices.Any(i => i < 0))
            throw new ArgumentException("Индекс вершины не может быть отрицательным.", nameof(vertexIndices));

        _indices = (int[])vertexIndices.Clone();
    }

    public IReadOnlyList<int> VertexIndices => _indices;

    public int VertexCount => _indices.Length;

    public bool IsTriangle => _indices.Length == 3;

    public override string ToString() => $"Polygon[{string.Join(", ", _indices)}]";
}
