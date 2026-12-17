using System.Drawing.Imaging;
using System.Runtime.InteropServices;
using DepthMap.Core.Geometry;

namespace DepthMap.App;

internal static class SurfaceRasterizer
{
    private readonly record struct ScreenPoint(double X, double Y, double Depth);

    public static Bitmap Render(Mesh mesh, Lab4Config config)
    {
        if (mesh.VertexNormals is not { } normals || mesh.Polygons.Count == 0)
            throw new InvalidDataException("Для отображения нужна непустая сетка с нормалями.");

        var target = Lab4Config.Vector(config.Camera.Target);
        var position = Lab4Config.Vector(config.Camera.Position);
        var view = (position - target).Normalized();
        var referenceUp = Math.Abs(view.Y) > 0.99 ? new Vector3D(0, 0, 1) : new Vector3D(0, 1, 0);
        var right = Vector3D.Cross(referenceUp, view).Normalized();
        var up = Vector3D.Cross(view, right);
        var points = mesh.Vertices.Select(p =>
        {
            var offset = new Vector3D(p.X, p.Y, p.Z) - target;
            return new ScreenPoint(Vector3D.Dot(offset, right), Vector3D.Dot(offset, up),
                Vector3D.Dot(position - target - offset, view));
        }).ToArray();

        int width = config.Render.Width, height = config.Render.Height;
        double scale = 0.46 * Math.Min(
            width / Math.Max(1e-10, points.Max(p => Math.Abs(p.X))),
            height / Math.Max(1e-10, points.Max(p => Math.Abs(p.Y))));
        for (int i = 0; i < points.Length; i++)
            points[i] = points[i] with { X = width * 0.5 + scale * points[i].X,
                Y = height * 0.5 - scale * points[i].Y };

        int[] pixels = new int[width * height];
        var background = config.Render.Background;
        Array.Fill(pixels, SurfaceLighting.Pack(background[0], background[1], background[2]));
        double[] depth = new double[pixels.Length];
        Array.Fill(depth, double.PositiveInfinity);
        var lighting = new SurfaceLighting(config, view);

        foreach (var polygon in mesh.Polygons)
        {
            var indices = polygon.VertexIndices;
            int ia = indices[0], ib = indices[1], ic = indices[2];
            var a = points[ia];
            var b = points[ib];
            var c = points[ic];
            double area = Edge(a, b, c.X, c.Y);
            if (Math.Abs(area) < 1e-10) continue;

            int minX = Math.Max(0, (int)Math.Floor(Math.Min(a.X, Math.Min(b.X, c.X))));
            int maxX = Math.Min(width - 1, (int)Math.Floor(Math.Max(a.X, Math.Max(b.X, c.X))));
            int minY = Math.Max(0, (int)Math.Floor(Math.Min(a.Y, Math.Min(b.Y, c.Y))));
            int maxY = Math.Min(height - 1, (int)Math.Floor(Math.Max(a.Y, Math.Max(b.Y, c.Y))));
            for (int y = minY; y <= maxY; y++)
            for (int x = minX; x <= maxX; x++)
            {
                double wa = Edge(b, c, x + 0.5, y + 0.5) / area;
                double wb = Edge(c, a, x + 0.5, y + 0.5) / area;
                double wc = 1 - wa - wb;
                if (wa < -1e-9 || wb < -1e-9 || wc < -1e-9) continue;

                int index = y * width + x;
                double z = wa * a.Depth + wb * b.Depth + wc * c.Depth;
                if (z <= 0 || z >= depth[index]) continue;

                var normal = (normals[ia] * wa + normals[ib] * wb + normals[ic] * wc).Normalized();
                if (Vector3D.Dot(normal, view) < 0) normal = -normal;
                depth[index] = z;
                pixels[index] = lighting.Shade(normal);
            }
        }

        return ToBitmap(pixels, width, height);
    }

    private static double Edge(ScreenPoint a, ScreenPoint b, double x, double y) =>
        (b.X - a.X) * (y - a.Y) - (b.Y - a.Y) * (x - a.X);

    private static Bitmap ToBitmap(int[] pixels, int width, int height)
    {
        var bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
        var data = bitmap.LockBits(new Rectangle(0, 0, width, height),
            ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);
        try
        {
            for (int y = 0; y < height; y++)
                Marshal.Copy(pixels, y * width, IntPtr.Add(data.Scan0, y * data.Stride), width);
        }
        finally { bitmap.UnlockBits(data); }
        return bitmap;
    }
}
