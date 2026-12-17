using DepthMap.Core.Geometry;

namespace DepthMap.Processing.Projection;

// Способ перевода отсчёта карты глубины (строка, столбец, глубина) в точку пространства
public interface IProjection
{
    string Name { get; }

    Point3D Project(int row, int column, double depth, int height, int width);
}
