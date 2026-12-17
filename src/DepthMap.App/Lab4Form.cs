using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using DepthMap.Input;
using DepthMap.Pipeline;
using DepthMap.Processing.Projection;

namespace DepthMap.App;

internal sealed class Lab4Form : Form
{
    private readonly PictureBox _canvas = new() { Dock = DockStyle.Fill, SizeMode = PictureBoxSizeMode.Zoom,
        BackColor = Color.FromArgb(25, 27, 32) };
    private readonly ToolStripLabel _summary = new();
    private readonly ToolStripButton _save = new("Сохранить PNG") { Enabled = false };

    public Lab4Form()
    {
        Text = "ЛР4 — Формирование изображения трёхмерной поверхности";
        ClientSize = new(960, 720);
        MinimumSize = new(540, 420);
        var open = new ToolStripButton("Открыть JSON");
        open.Click += (_, _) =>
        {
            using var dialog = new OpenFileDialog { Filter = "Конфигурация JSON|*.json" };
            if (dialog.ShowDialog(this) == DialogResult.OK) Open(dialog.FileName);
        };
        _save.Click += (_, _) =>
        {
            using var dialog = new SaveFileDialog { Filter = "Изображение PNG|*.png", DefaultExt = "png" };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            TryRun(() => _canvas.Image!.Save(dialog.FileName, ImageFormat.Png));
        };
        var toolbar = new ToolStrip(open, _save, new ToolStripSeparator(), _summary);
        Controls.Add(_canvas);
        Controls.Add(toolbar);
    }

    public void Open(string path) => TryRun(() =>
    {
        var config = Lab4Config.Load(path);
        var bitmap = Run(config, out string summary);
        var previous = _canvas.Image;
        _canvas.Image = bitmap;
        previous?.Dispose();
        Text = $"ЛР4 — {Path.GetFileName(path)}";
        _summary.Text = summary;
        _save.Enabled = true;
    });

    public static Bitmap Run(Lab4Config config, out string summary)
    {
        var pipeline = new ConversionPipeline(new OrthographicProjection());
        var result = pipeline.Run(new DatFileSource(config.Input.FileName));
        var bitmap = SurfaceRasterizer.Render(result.Mesh, config);
        try
        {
            string target = config.Output.FileName;
            Directory.CreateDirectory(Path.GetDirectoryName(target)!);
            string temporary = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
            try
            {
                pipeline.Export(result, config.Exporter(), temporary);
                File.Move(temporary, target, overwrite: true);
            }
            finally { if (File.Exists(temporary)) File.Delete(temporary); }

            summary = $"{config.ReflectionModel.Type} • {result.Map.Width} × {result.Map.Height} • " +
                $"{result.Mesh.Vertices.Count:N0} вершин • {result.Mesh.Polygons.Count:N0} треуг. • " +
                $"Экспорт: {Path.GetFileName(target)}";
            return bitmap;
        }
        catch
        {
            bitmap.Dispose();
            throw;
        }
    }

    private void TryRun(Action action)
    {
        try { action(); }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException
            or ArgumentException or System.Text.Json.JsonException or ExternalException)
        {
            MessageBox.Show(this, ex.Message, "Ошибка ЛР4", MessageBoxButtons.OK, MessageBoxIcon.Error);
        }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) _canvas.Image?.Dispose();
        base.Dispose(disposing);
    }
}
