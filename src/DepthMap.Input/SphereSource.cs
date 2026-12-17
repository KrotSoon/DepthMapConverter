namespace DepthMap.Input;

// Тестовая карта: видимая половина сферы радиуса R, центр на глубине centerDepth.
// d = centerDepth - sqrt(R^2 - dx^2 - dy^2), вне сферы 0 (фон)
public sealed class SphereSource : FunctionSource
{
    public SphereSource(int height = 480, int width = 640, double radius = 150, double centerDepth = 300)
        : base(height, width, (row, column) => Depth(row, column, height, width, radius, centerDepth),
            FormattableString.Invariant($"Сфера R={radius}, центр на глубине {centerDepth} ({height}×{width})"))
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(radius);
        if (centerDepth <= radius)
            throw new ArgumentOutOfRangeException(nameof(centerDepth), "Сфера должна целиком лежать перед камерой.");
    }

    private static double Depth(int row, int column, int height, int width, double radius, double centerDepth)
    {
        double dx = column - (width - 1) / 2.0;
        double dy = row - (height - 1) / 2.0;
        double h2 = radius * radius - dx * dx - dy * dy;
        return h2 > 0 ? centerDepth - Math.Sqrt(h2) : 0.0;
    }
}
