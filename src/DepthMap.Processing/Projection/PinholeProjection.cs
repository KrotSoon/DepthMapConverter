using DepthMap.Core.Geometry;

namespace DepthMap.Processing.Projection;

// Перспективная проекция по модели камеры-обскуры (pinhole)
public sealed class PinholeProjection : IProjection
{
    public PinholeProjection(double focalX = 525.0, double focalY = 525.0, double? centerX = null, double? centerY = null)
    {
        if (!(focalX > 0)) throw new ArgumentOutOfRangeException(nameof(focalX));
        if (!(focalY > 0)) throw new ArgumentOutOfRangeException(nameof(focalY));
        FocalX = focalX;
        FocalY = focalY;
        CenterX = centerX;
        CenterY = centerY;
    }

    public double FocalX { get; }

    public double FocalY { get; }

    public double? CenterX { get; }

    public double? CenterY { get; }

    public string Name => "Перспективная (pinhole)";

    public Point3D Project(int row, int column, double depth, int height, int width)
    {
        double cx = CenterX ?? (width - 1) / 2.0;
        double cy = CenterY ?? (height - 1) / 2.0;
        return new Point3D(
            (column - cx) * depth / FocalX,
            (cy - row) * depth / FocalY,
            -depth);
    }
}
