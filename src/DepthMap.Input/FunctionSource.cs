using DepthMap.Core.Maps;

namespace DepthMap.Input;

// Карта строится в памяти по функции z = f(row, column), файл не нужен
public class FunctionSource : IDepthMapSource
{
    private readonly Func<int, int, double> _depth;

    public FunctionSource(int height, int width, Func<int, int, double> depth, string description)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        ArgumentNullException.ThrowIfNull(depth);
        Height = height;
        Width = width;
        _depth = depth;
        Description = description;
    }

    public int Height { get; }

    public int Width { get; }

    public string Description { get; }

    public DepthMapData Load()
    {
        var map = new DepthMapData(Height, Width);
        for (int row = 0; row < Height; row++)
        for (int column = 0; column < Width; column++)
            map[row, column] = _depth(row, column);
        return map;
    }
}
