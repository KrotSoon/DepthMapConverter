namespace DepthMap.Core.Maps;

// Сводная информация о карте глубины
public sealed record DepthMapStatistics(
    int Height,
    int Width,
    int ObjectSamples,
    double MinDepth,
    double MaxDepth,
    double MeanDepth)
{
    public double ObjectPercent => 100.0 * ObjectSamples / (Height * (double)Width);

    public override string ToString() => string.Create(System.Globalization.CultureInfo.InvariantCulture,
        $"{Height}×{Width}, объект: {ObjectSamples} отсч. ({ObjectPercent:F1} %), глубина {MinDepth:F3}…{MaxDepth:F3}");
}
