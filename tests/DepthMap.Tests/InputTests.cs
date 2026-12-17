using DepthMap.Core.Maps;
using DepthMap.Input;

namespace DepthMap.Tests;

public class InputTests
{
    [Fact]
    public void DatWriteThenRead_ReturnsIdenticalMap()
    {
        var original = new DepthMapData(3, 4, [0, 1.5, 2.25, 0, 3.1, 0, 4.75, 5, 0, 6.0000001, 7, 8.125]);

        using var stream = new MemoryStream();
        DatFileWriter.Write(original, stream);
        Assert.Equal(DatFileSource.HeaderSize + 12 * DatFileSource.ValueSize, stream.Length);

        stream.Position = 0;
        DepthMapData restored = DatFileSource.Read(stream);

        Assert.Equal(3, restored.Height);
        Assert.Equal(4, restored.Width);
        Assert.True(original.Values.SequenceEqual(restored.Values));
    }

    [Fact]
    public void DatRead_RejectsTruncatedFile()
    {
        using var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            w.Write(10.0); // Height
            w.Write(10.0); // Width
            w.Write(1.0);  // вместо 100 значений — одно
        }
        stream.Position = 0;
        Assert.Throws<InvalidDataException>(() => DatFileSource.Read(stream));
    }

    [Fact]
    public void DatRead_RejectsFractionalHeader()
    {
        using var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream, System.Text.Encoding.UTF8, leaveOpen: true))
        {
            w.Write(2.5);
            w.Write(2.0);
        }
        stream.Position = 0;
        Assert.Throws<InvalidDataException>(() => DatFileSource.Read(stream));
    }

    [Fact]
    public void Variant8File_HasExpectedHeaderAndContent()
    {
        DepthMapData map = new DatFileSource(TestData.Find("DepthMap_8.dat")).Load();
        DepthMapStatistics stats = map.GetStatistics();

        Assert.Equal(480, map.Height);
        Assert.Equal(640, map.Width);
        Assert.Equal(22763, stats.ObjectSamples);
        Assert.InRange(stats.MinDepth, 266.88, 266.89);
        Assert.InRange(stats.MaxDepth, 374.83, 374.84);
    }

    [Fact]
    public void Variant8File_LosesInformationWhenStoredAsFloat()
    {
        // Обоснование требования «расширять до 8 байт»: при хранении в 32-битном float
        // практически все значения глубины искажаются.
        DepthMapData map = new DatFileSource(TestData.Find("DepthMap_8.dat")).Load();
        int changed = 0, total = 0;
        foreach (double v in map.Values)
        {
            if (v == 0) continue;
            total++;
            if ((double)(float)v != v) changed++;
        }
        Assert.True(changed > total * 0.99, $"Изменилось {changed} из {total} значений");
    }

    [Fact]
    public void SphereSource_BuildsMapInMemoryWithoutFile()
    {
        DepthMapData map = new SphereSource(height: 101, width: 101, radius: 40, centerDepth: 200).Load();

        Assert.Equal(160, map[50, 50], 10);           // ближайшая точка: 200 − 40
        Assert.Equal(DepthMapData.Background, map[0, 0]); // угол вне сферы — фон
        Assert.True(map.GetStatistics().ObjectSamples > 0);
    }
}
