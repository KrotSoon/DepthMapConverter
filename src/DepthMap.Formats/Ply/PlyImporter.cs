using System.Globalization;
using DepthMap.Core.Geometry;

namespace DepthMap.Formats.Ply;

// Чтение полигональной модели из файла PLY в формате ASCII
public static class PlyImporter
{
    public static Mesh Load(string path)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(path);
        using var reader = new StreamReader(path);
        return Read(reader);
    }

    public static Mesh Read(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        Header header = ReadHeader(reader);

        var mesh = new Mesh(header.VertexCount, header.FaceCount);
        var normals = header.HasNormals ? new Vector3D[header.VertexCount] : null;

        foreach (Element element in header.Elements)
        {
            for (int i = 0; i < element.Count; i++)
            {
                string[] tokens = NextDataLine(reader, element.Name);
                if (element.Name == "vertex")
                    ReadVertex(tokens, element, mesh, normals);
                else if (element.Name == "face")
                    ReadFace(tokens, mesh);
                // Прочие элементы (edge, material и т. п.) пропускаются.
            }
        }

        if (normals is not null) mesh.SetVertexNormals(normals);
        return mesh;
    }

    private static void ReadVertex(string[] t, Element e, Mesh mesh, Vector3D[]? normals)
    {
        double Get(string name) => Parse(t[e.PropertyIndex(name)]);
        int index = mesh.AddVertex(new Point3D(Get("x"), Get("y"), Get("z")));
        if (normals is not null)
            normals[index] = new Vector3D(Get("nx"), Get("ny"), Get("nz"));
    }

    private static void ReadFace(string[] t, Mesh mesh)
    {
        int n = int.Parse(t[0], CultureInfo.InvariantCulture);
        if (t.Length < n + 1) throw new InvalidDataException("Грань содержит меньше индексов, чем объявлено.");
        var indices = new int[n];
        for (int k = 0; k < n; k++)
            indices[k] = int.Parse(t[k + 1], CultureInfo.InvariantCulture);
        mesh.AddPolygon(new Polygon(indices));
    }

    private static Header ReadHeader(TextReader reader)
    {
        if (reader.ReadLine()?.Trim() != "ply")
            throw new InvalidDataException("Файл не является PLY: отсутствует сигнатура 'ply'.");

        var elements = new List<Element>();
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            string[] t = Split(line);
            if (t.Length == 0 || t[0] is "comment" or "obj_info") continue;

            switch (t[0])
            {
                case "format":
                    if (t.Length < 2 || t[1] != "ascii")
                        throw new InvalidDataException($"Поддерживается только формат ascii, в файле: {line}.");
                    break;
                case "element":
                    elements.Add(new Element(t[1], int.Parse(t[2], CultureInfo.InvariantCulture)));
                    break;
                case "property":
                    if (elements.Count == 0) throw new InvalidDataException("Свойство объявлено вне элемента.");
                    elements[^1].Properties.Add(t[^1]);
                    break;
                case "end_header":
                    return new Header(elements);
            }
        }
        throw new InvalidDataException("Не найден конец заголовка end_header.");
    }

    private static string[] NextDataLine(TextReader reader, string elementName)
    {
        string? line;
        do
        {
            line = reader.ReadLine() ?? throw new InvalidDataException($"Неожиданный конец файла при чтении '{elementName}'.");
        } while (string.IsNullOrWhiteSpace(line));
        return Split(line);
    }

    private static string[] Split(string line) =>
        line.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries);

    private static double Parse(string s) => double.Parse(s, NumberStyles.Float, CultureInfo.InvariantCulture);

    private sealed class Element(string name, int count)
    {
        public string Name { get; } = name;
        public int Count { get; } = count;
        public List<string> Properties { get; } = [];

        public int PropertyIndex(string property)
        {
            int i = Properties.IndexOf(property);
            return i >= 0 ? i : throw new InvalidDataException($"У элемента '{Name}' нет свойства '{property}'.");
        }
    }

    private sealed class Header(List<Element> elements)
    {
        public List<Element> Elements { get; } = elements;
        private Element? Vertex => Elements.Find(e => e.Name == "vertex");
        public int VertexCount => Vertex?.Count ?? 0;
        public int FaceCount => Elements.Find(e => e.Name == "face")?.Count ?? 0;
        public bool HasNormals => Vertex is { } v && v.Properties.Contains("nx") && v.Properties.Contains("ny") && v.Properties.Contains("nz");
    }
}
