using System.Diagnostics;
using System.Globalization;
using DepthMap.Core.Geometry;
using DepthMap.Core.Maps;
using DepthMap.Formats;
using DepthMap.Input;
using DepthMap.Processing.Meshing;
using DepthMap.Processing.Normals;
using DepthMap.Processing.Projection;

namespace DepthMap.Pipeline;

// Конвейер преобразования карты глубины в трёхмерную оболочку
public sealed class ConversionPipeline
{
    public ConversionPipeline(IProjection projection, MeshBuilderOptions? options = null)
    {
        Projection = projection ?? throw new ArgumentNullException(nameof(projection));
        Options = options ?? MeshBuilderOptions.Default;
    }

    public IProjection Projection { get; }

    public MeshBuilderOptions Options { get; }

    public ConversionResult Run(IDepthMapSource source)
    {
        ArgumentNullException.ThrowIfNull(source);
        var times = new List<(string, TimeSpan)>();

        DepthMapData map = Measure("Формирование карты в памяти", times, source.Load);
        DepthMapStatistics stats = map.GetStatistics();
        Mesh mesh = Measure("Построение полигональной сетки", times, () => new MeshBuilder(Projection, Options).Build(map));
        Measure("Расчёт нормалей вершин", times, () => { NormalCalculator.Apply(mesh); return 0; });

        string tag = source is DatFileSource dat
            ? "file " + Path.GetFileName(dat.Path)
            : source.GetType().Name;
        return new ConversionResult(source.Description, tag, map, stats, mesh, times);
    }

    public TimeSpan Export(ConversionResult result, IMeshExporter exporter, string path)
    {
        ArgumentNullException.ThrowIfNull(result);
        ArgumentNullException.ThrowIfNull(exporter);

        var sw = Stopwatch.StartNew();
        exporter.ExportToFile(result.Mesh, path, BuildComments(result));
        return sw.Elapsed;
    }

    private IEnumerable<string> BuildComments(ConversionResult r)
    {
        CultureInfo c = CultureInfo.InvariantCulture;
        yield return $"Source: {r.SourceTag}";
        yield return string.Create(c, $"Depth map: {r.Map.Height} x {r.Map.Width}, object samples: {r.Statistics.ObjectSamples}");
        yield return string.Create(c, $"Depth range: {r.Statistics.MinDepth:R} .. {r.Statistics.MaxDepth:R}");
        yield return $"Projection: {Projection.GetType().Name}";
        yield return "Axes: X right, Y up, Z = -depth (towards viewer)";
    }

    private static T Measure<T>(string stage, List<(string, TimeSpan)> times, Func<T> action)
    {
        var sw = Stopwatch.StartNew();
        T result = action();
        times.Add((stage, sw.Elapsed));
        return result;
    }
}
