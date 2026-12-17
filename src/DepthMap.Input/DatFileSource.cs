using DepthMap.Core.Maps;

namespace DepthMap.Input;

// Чтение карты глубины из бинарного файла .dat
public sealed class DatFileSource : IDepthMapSource
{
    public const int ValueSize = sizeof(double);

    public const int HeaderSize = 2 * ValueSize;

    public DatFileSource(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        Path = path;
    }

    public string Path { get; }

    public string Description => $"Файл {System.IO.Path.GetFileName(Path)}";

    public DepthMapData Load()
    {
        using FileStream stream = File.OpenRead(Path);
        return Read(stream);
    }

    public static DepthMapData Read(Stream stream)
    {
        ArgumentNullException.ThrowIfNull(stream);
        using var reader = new BinaryReader(stream, System.Text.Encoding.UTF8, leaveOpen: true);

        int height = ReadDimension(reader, "Height");
        int width = ReadDimension(reader, "Width");

        long expected = (long)height * width * ValueSize;
        if (stream.CanSeek)
        {
            long available = stream.Length - stream.Position;
            if (available < expected)
                throw new InvalidDataException(
                    $"Файл повреждён: для карты {height}×{width} нужно {expected} байт данных, доступно {available}.");
        }

        // Значения читаются как double без какого-либо преобразования типа.
        var map = new DepthMapData(height, width);
        for (int row = 0; row < height; row++)
        for (int column = 0; column < width; column++)
            map[row, column] = reader.ReadDouble();

        return map;
    }

    private static int ReadDimension(BinaryReader reader, string name)
    {
        double value;
        try
        {
            value = reader.ReadDouble();
        }
        catch (EndOfStreamException ex)
        {
            throw new InvalidDataException($"Файл слишком короткий: не удалось прочитать {name}.", ex);
        }

        if (!double.IsFinite(value) || value < 1 || value > int.MaxValue || value != Math.Floor(value))
            throw new InvalidDataException($"Некорректное значение {name} в заголовке: {value}.");

        return (int)value;
    }
}
