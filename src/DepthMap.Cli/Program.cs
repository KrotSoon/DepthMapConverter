using System.Globalization;
using DepthMap.Formats.Ply;
using DepthMap.Input;
using DepthMap.Pipeline;
using DepthMap.Processing.Meshing;
using DepthMap.Processing.Projection;

// Консольная конвертация карты глубины:
//   depthmap-cli <input.dat | sphere> <output.ply> [--max-jump N] [--pinhole F]
// Вместо файла можно указать «sphere» — тогда карта формируется генератором в памяти.

Console.OutputEncoding = System.Text.Encoding.UTF8;
CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;

if (args.Length < 2)
{
    Console.WriteLine("Использование: depthmap-cli <input.dat | sphere> <output.ply> [--max-jump N] [--pinhole F]");
    return 1;
}

string input = args[0], output = args[1];
double maxJump = double.PositiveInfinity;
IProjection projection = new OrthographicProjection();

for (int i = 2; i < args.Length; i++)
{
    switch (args[i])
    {
        case "--max-jump" when i + 1 < args.Length:
            maxJump = double.Parse(args[++i], CultureInfo.InvariantCulture);
            break;
        case "--pinhole" when i + 1 < args.Length:
            double f = double.Parse(args[++i], CultureInfo.InvariantCulture);
            projection = new PinholeProjection(f, f);
            break;
        default:
            Console.Error.WriteLine($"Неизвестный параметр: {args[i]}");
            return 1;
    }
}

IDepthMapSource source = input.Equals("sphere", StringComparison.OrdinalIgnoreCase)
    ? new SphereSource()
    : new DatFileSource(input);

try
{
    var pipeline = new ConversionPipeline(projection, new MeshBuilderOptions { MaxDepthJump = maxJump });
    ConversionResult result = pipeline.Run(source);
    TimeSpan exportTime = pipeline.Export(result, new PlyExporter(), output);

    Console.WriteLine($"Источник:   {result.SourceDescription}");
    Console.WriteLine($"Карта:      {result.Statistics}");
    Console.WriteLine($"Проекция:   {projection.Name}");
    Console.WriteLine($"Модель:     вершин {result.Mesh.Vertices.Count}, граней {result.Mesh.Polygons.Count}");
    var (min, max) = result.Mesh.GetBounds();
    Console.WriteLine($"Габариты:   {min} … {max}");
    foreach (var (stage, duration) in result.StageTimes)
        Console.WriteLine($"  {stage,-32} {duration.TotalMilliseconds,8:F1} мс");
    Console.WriteLine($"  {"Экспорт в PLY",-32} {exportTime.TotalMilliseconds,8:F1} мс");
    Console.WriteLine($"Файл:       {Path.GetFullPath(output)} ({new FileInfo(output).Length / 1024} КБ)");
    return 0;
}
catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException)
{
    Console.Error.WriteLine($"Ошибка: {ex.Message}");
    return 2;
}
