namespace DepthMap.Core.Maps;

// Карта глубины в оперативной памяти
public sealed class DepthMapData
{
    public const double Background = 0.0;

    private readonly double[] _values;

    public DepthMapData(int height, int width)
    {
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(height);
        ArgumentOutOfRangeException.ThrowIfNegativeOrZero(width);
        Height = height;
        Width = width;
        _values = new double[checked(height * width)];
    }

    public DepthMapData(int height, int width, ReadOnlySpan<double> rowMajorValues) : this(height, width)
    {
        if (rowMajorValues.Length != _values.Length)
            throw new ArgumentException(
                $"Ожидалось {_values.Length} значений ({height}×{width}), получено {rowMajorValues.Length}.",
                nameof(rowMajorValues));
        rowMajorValues.CopyTo(_values);
    }

    public int Height { get; }

    public int Width { get; }

    public int Count => _values.Length;

    public double this[int row, int column]
    {
        get => _values[Offset(row, column)];
        set => _values[Offset(row, column)] = value;
    }

    public ReadOnlySpan<double> Values => _values;

    public bool IsObject(int row, int column)
    {
        double v = this[row, column];
        return v != Background && double.IsFinite(v);
    }

    public DepthMapStatistics GetStatistics()
    {
        int objectCount = 0;
        double min = double.MaxValue, max = double.MinValue, sum = 0;
        foreach (double v in _values)
        {
            if (v == Background || !double.IsFinite(v)) continue;
            objectCount++;
            sum += v;
            if (v < min) min = v;
            if (v > max) max = v;
        }

        return objectCount == 0
            ? new DepthMapStatistics(Height, Width, 0, double.NaN, double.NaN, double.NaN)
            : new DepthMapStatistics(Height, Width, objectCount, min, max, sum / objectCount);
    }

    public DepthMapData Clone() => new(Height, Width, _values);

    private int Offset(int row, int column)
    {
        if ((uint)row >= (uint)Height) throw new ArgumentOutOfRangeException(nameof(row));
        if ((uint)column >= (uint)Width) throw new ArgumentOutOfRangeException(nameof(column));
        return row * Width + column;
    }
}
