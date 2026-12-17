using System.Text.Json;
using DepthMap.Core.Geometry;
using DepthMap.Formats;
using DepthMap.Formats.Ply;

namespace DepthMap.App;

internal sealed record Lab4Config(Lab4Config.InputConfig Input, Lab4Config.OutputConfig Output,
    Lab4Config.MaterialConfig ReflectionModel, Lab4Config.LightConfig Light, Lab4Config.CameraConfig Camera, Lab4Config.FrameConfig Render)
{
    internal sealed record InputConfig(string FileName);
    internal sealed record OutputConfig(string FileName, string Format);
    internal sealed record MaterialConfig(string Type, double Diffuse = 0.8, double Specular = 0.55,
        double Shininess = 36, double RoughnessDegrees = 40);
    internal sealed record LightConfig(double[] Direction, int[] Color, double Intensity = 1);
    internal sealed record CameraConfig(double[] Position, double[] Target);
    internal sealed record FrameConfig(int Width, int Height, int[] MaterialColor, int[] Background);

    public static Lab4Config Load(string path)
    {
        path = Path.GetFullPath(path);
        var config = JsonSerializer.Deserialize<Lab4Config>(File.ReadAllText(path),
            new JsonSerializerOptions { PropertyNamingPolicy = JsonNamingPolicy.SnakeCaseLower,
                UnmappedMemberHandling = System.Text.Json.Serialization.JsonUnmappedMemberHandling.Disallow });
        if (config is not { Input: not null, Output: not null, ReflectionModel: not null,
            Light: not null, Camera: not null, Render: not null })
            throw new InvalidDataException("Укажите input, output, reflection_model, light, camera и render.");
        var exporter = config.Exporter();
        if (string.IsNullOrWhiteSpace(config.Input.FileName) ||
            !string.Equals(Path.GetExtension(config.Input.FileName), ".dat", StringComparison.OrdinalIgnoreCase) ||
            string.IsNullOrWhiteSpace(config.Output.FileName) ||
            !string.Equals(Path.GetExtension(config.Output.FileName), exporter.FileExtension,
                StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("Входной файл должен иметь расширение .dat, выходной — соответствовать output.format.");
        var material = config.ReflectionModel;
        if (material.Type is not ("lambert" or "blinn_phong" or "oren_nayar"))
            throw new InvalidDataException("Модель должна быть lambert, blinn_phong или oren_nayar.");
        Range(material.Diffuse, 0, 1, "diffuse");
        Range(material.Specular, 0, 1, "specular");
        Range(material.Shininess, 1, 512, "shininess");
        Range(material.RoughnessDegrees, 0, 90, "roughness_degrees");
        Range(config.Light.Intensity, 0, 10, "intensity");
        if (Vector(config.Light.Direction).Normalized() == Vector3D.Zero)
            throw new InvalidDataException("Направление света должно быть ненулевым.");
        if ((Vector(config.Camera.Position) - Vector(config.Camera.Target)).Normalized() == Vector3D.Zero)
            throw new InvalidDataException("Позиция камеры должна отличаться от цели.");
        Range(config.Render.Width, 64, 2048, "width");
        Range(config.Render.Height, 64, 2048, "height");
        ValidateColor(config.Light.Color);
        ValidateColor(config.Render.MaterialColor);
        ValidateColor(config.Render.Background);
        string directory = Path.GetDirectoryName(path)!;
        return config with
        {
            Input = new(Path.GetFullPath(config.Input.FileName, directory)),
            Output = config.Output with { FileName = Path.GetFullPath(config.Output.FileName, directory) }
        };
    }

    public IMeshExporter Exporter() => Output.Format switch
    {
        "ply" => new PlyExporter(),
        "obj" => new ObjExporter(),
        "stl" => new StlExporter(),
        _ => throw new InvalidDataException("Допустимые форматы экспорта: ply, obj, stl.")
    };

    public static Vector3D Vector(double[]? value)
    {
        if (value is not { Length: 3 } || value.Any(n => !double.IsFinite(n) || Math.Abs(n) > 1e9))
            throw new InvalidDataException("Задайте вектор из трёх конечных чисел (по модулю не более 1e9).");
        return new(value[0], value[1], value[2]);
    }

    private static void Range(double value, double min, double max, string field)
    {
        if (!double.IsFinite(value) || value < min || value > max)
            throw new InvalidDataException($"{field}: допустимый диапазон {min}…{max}.");
    }

    private static void ValidateColor(int[]? value)
    {
        if (value is not { Length: 3 } || value.Any(n => n is < 0 or > 255))
            throw new InvalidDataException("Цвет RGB должен содержать три целых числа от 0 до 255.");
    }
}
