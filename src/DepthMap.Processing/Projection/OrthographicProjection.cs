using DepthMap.Core.Geometry;

namespace DepthMap.Processing.Projection;

// Ортографическая (параллельная) проекция
public sealed class OrthographicProjection : IProjection
{
    public OrthographicProjection(double pixelSize = 1.0, double depthScale = 1.0)
    {
        if (!(pixelSize > 0)) throw new ArgumentOutOfRangeException(nameof(pixelSize));
        if (!(depthScale > 0)) throw new ArgumentOutOfRangeException(nameof(depthScale));
        PixelSize = pixelSize;
        DepthScale = depthScale;
    }

    public double PixelSize { get; }

    public double DepthScale { get; }

    public string Name => "Ортографическая";

    public Point3D Project(int row, int column, double depth, int height, int width)
    {
        double cx = (width - 1) / 2.0;
        double cy = (height - 1) / 2.0;
        return new Point3D(
            (column - cx) * PixelSize,
            (cy - row) * PixelSize,
            -depth * DepthScale);
    }
}
