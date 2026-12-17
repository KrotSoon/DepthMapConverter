using DepthMap.Core.Geometry;
using DepthMap.Core.Maps;
using DepthMap.Processing.Projection;

namespace DepthMap.Processing.Meshing;

// Построение полигональной сетки (трёхмерной оболочки) по карте глубины
public sealed class MeshBuilder
{
    private readonly IProjection _projection;
    private readonly MeshBuilderOptions _options;

    public MeshBuilder(IProjection projection, MeshBuilderOptions? options = null)
    {
        _projection = projection ?? throw new ArgumentNullException(nameof(projection));
        _options = options ?? MeshBuilderOptions.Default;
    }

    public Mesh Build(DepthMapData map)
    {
        ArgumentNullException.ThrowIfNull(map);
        int height = map.Height, width = map.Width;

        // Проход 1: определяем треугольники в терминах номеров пикселей (row * width + column)
        // и отмечаем пиксели, которые реально используются гранями.
        var triangles = new List<(int A, int B, int C)>();
        var used = new bool[map.Count];

        for (int row = 0; row < height - 1; row++)
        for (int column = 0; column < width - 1; column++)
            AddCellTriangles(map, row, column, triangles, used);

        // Проход 2: создаём вершины только для используемых пикселей; одиночные точки
        // без граней в оболочку не попадают. Индекс вершины сохраняется в карте индексов.
        var vertexIndex = new int[map.Count];
        int vertexCount = used.Count(u => u);
        var mesh = new Mesh(vertexCount, triangles.Count);

        for (int row = 0; row < height; row++)
        for (int column = 0; column < width; column++)
        {
            int pixel = row * width + column;
            if (!used[pixel]) continue;
            Point3D point = _projection.Project(row, column, map[row, column], height, width);
            vertexIndex[pixel] = mesh.AddVertex(point);
        }

        foreach (var (a, b, c) in triangles)
            mesh.AddTriangle(vertexIndex[a], vertexIndex[b], vertexIndex[c]);

        return mesh;
    }

    private void AddCellTriangles(DepthMapData map, int row, int column,
        List<(int, int, int)> triangles, bool[] used)
    {
        int width = map.Width;
        int tl = row * width + column, tr = tl + 1;
        int bl = tl + width, br = bl + 1;

        bool hasTl = map.IsObject(row, column), hasTr = map.IsObject(row, column + 1);
        bool hasBl = map.IsObject(row + 1, column), hasBr = map.IsObject(row + 1, column + 1);
        int validCount = (hasTl ? 1 : 0) + (hasTr ? 1 : 0) + (hasBl ? 1 : 0) + (hasBr ? 1 : 0);

        if (validCount == 4)
        {
            TryAdd(map, bl, br, tr, triangles, used);
            TryAdd(map, bl, tr, tl, triangles, used);
        }
        else if (validCount == 3 && _options.FillPartialCells)
        {
            if (!hasTl) TryAdd(map, bl, br, tr, triangles, used);
            else if (!hasBr) TryAdd(map, bl, tr, tl, triangles, used);
            else if (!hasTr) TryAdd(map, tl, bl, br, triangles, used);
            else TryAdd(map, tl, br, tr, triangles, used); // нет bl
        }
    }

    private void TryAdd(DepthMapData map, int a, int b, int c, List<(int, int, int)> triangles, bool[] used)
    {
        ReadOnlySpan<double> values = map.Values;
        double da = values[a], db = values[b], dc = values[c];
        double jump = Math.Max(da, Math.Max(db, dc)) - Math.Min(da, Math.Min(db, dc));
        if (jump > _options.MaxDepthJump) return;

        triangles.Add((a, b, c));
        used[a] = used[b] = used[c] = true;
    }
}
