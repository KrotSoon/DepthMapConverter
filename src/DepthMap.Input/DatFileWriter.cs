using DepthMap.Core.Maps;

namespace DepthMap.Input;

// Запись карты в .dat (тот же формат, что читает DatFileSource)
public static class DatFileWriter
{
    public static void Save(DepthMapData map, string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using FileStream stream = File.Create(path);
        Write(map, stream);
    }

    public static void Write(DepthMapData map, Stream stream)
    {
        ArgumentNullException.ThrowIfNull(map);
        ArgumentNullException.ThrowIfNull(stream);
        using var writer = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true);

        writer.Write((double)map.Height);
        writer.Write((double)map.Width);
        foreach (double value in map.Values)
            writer.Write(value);
    }
}
