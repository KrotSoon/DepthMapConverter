using System.Globalization;
using DepthMap.Input;
using DepthMap.Rendering;

namespace DepthMap.App;

// Аргументы (необязательные), удобно для снимков в отчёт:
// DepthMapConverter [file.dat | sphere | model.ply] [--export out.ply] [--compare model.ply]
//   [--mode points|wire|solid] [--light none|lambert|phong] [--depth-color] [--no-axes]
//   [--yaw deg] [--pitch deg] [--zoom k] [--size WxH] [--snapshot out.png]
internal static class Program
{
    [STAThread]
    private static void Main(string[] args)
    {
        ApplicationConfiguration.Initialize();
        if (args is ["--lab4", var json, "--snapshot", var png])
        {
            using var image = Lab4Form.Run(Lab4Config.Load(json), out string summary);
            image.Save(png, System.Drawing.Imaging.ImageFormat.Png);
            Console.WriteLine(summary);
            return;
        }
        if (args.Length == 1 && args[0].EndsWith(".json", StringComparison.OrdinalIgnoreCase))
        {
            using var lab4 = new Lab4Form();
            lab4.Shown += (_, _) => lab4.Open(args[0]);
            Application.Run(lab4);
            return;
        }
        var form = new MainForm();
        var options = StartupOptions.Parse(args);
        form.Shown += (_, _) => options.Apply(form);
        Application.Run(form);
    }

    private sealed class StartupOptions
    {
        public string? Input, Export, Compare, Snapshot;
        public RenderMode? Mode;
        public LightingModel? Light;
        public bool DepthColor, NoAxes;
        public double? Yaw, Pitch, Zoom;
        public Size? Size;

        public static StartupOptions Parse(string[] args)
        {
            var o = new StartupOptions();
            for (int i = 0; i < args.Length; i++)
            {
                string Next() => i + 1 < args.Length ? args[++i] : throw new ArgumentException($"Нет значения для {args[i]}");
                double NextNumber() => double.Parse(Next(), CultureInfo.InvariantCulture);

                switch (args[i].ToLowerInvariant())
                {
                    case "--export": o.Export = Next(); break;
                    case "--compare": o.Compare = Next(); break;
                    case "--snapshot": o.Snapshot = Next(); break;
                    case "--mode":
                        o.Mode = Next() switch { "points" => RenderMode.Points, "wire" => RenderMode.Wireframe, _ => RenderMode.Solid };
                        break;
                    case "--light":
                        o.Light = Next() switch { "none" => LightingModel.None, "lambert" => LightingModel.Lambert, _ => LightingModel.BlinnPhong };
                        break;
                    case "--depth-color": o.DepthColor = true; break;
                    case "--no-axes": o.NoAxes = true; break;
                    case "--yaw": o.Yaw = NextNumber(); break;
                    case "--pitch": o.Pitch = NextNumber(); break;
                    case "--zoom": o.Zoom = NextNumber(); break;
                    case "--size":
                        string[] wh = Next().Split('x');
                        o.Size = new Size(int.Parse(wh[0], CultureInfo.InvariantCulture), int.Parse(wh[1], CultureInfo.InvariantCulture));
                        break;
                    default: o.Input = args[i]; break;
                }
            }
            return o;
        }

        public void Apply(MainForm form)
        {
            if (Size is { } size) form.ClientSize = size;

            if (Input is not null)
            {
                if (Input.Equals("sphere", StringComparison.OrdinalIgnoreCase)) form.LoadSource(new SphereSource());
                else if (Input.EndsWith(".ply", StringComparison.OrdinalIgnoreCase)) form.LoadPly(Input);
                else form.LoadSource(new DatFileSource(Input));
            }
            if (Export is not null) form.ExportTo(Export);
            if (Compare is not null) form.LoadPly(Compare);

            RenderSettings s = form.View.Settings;
            if (Mode is { } mode) s.Mode = mode;
            if (Light is { } light) s.Lighting = light;
            if (DepthColor) s.ColorByDepth = true;
            if (NoAxes) s.ShowAxes = false;
            if (Yaw is { } yaw) form.View.Camera.Yaw = yaw;
            if (Pitch is { } pitch) form.View.Camera.Pitch = pitch;
            if (Zoom is { } zoom) form.View.Camera.Zoom(1 / zoom);
            form.View.Invalidate();

            if (Snapshot is null) return;
            Application.DoEvents();
            using Bitmap image = form.View.CaptureImage();
            image.Save(Snapshot, System.Drawing.Imaging.ImageFormat.Png);
            form.Close();
        }
    }
}
