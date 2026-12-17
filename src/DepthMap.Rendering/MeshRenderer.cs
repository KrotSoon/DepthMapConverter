using DepthMap.Core.Geometry;
using OpenTK.Graphics.OpenGL;
using OpenTK.Mathematics;

namespace DepthMap.Rendering;

// Отрисовка полигональной модели средствами OpenGL
public sealed class MeshRenderer : IDisposable
{
    private const int DoublesPerVertex = 6;                       // x y z nx ny nz
    private const int Stride = DoublesPerVertex * sizeof(double); // 48 байт на вершину

    private ShaderProgram? _shader;
    private int _vertexBuffer, _indexBuffer;
    private int _vertexCount, _indexCount;
    private double _depthMin, _depthMax;

    public bool HasMesh => _vertexCount > 0;

    public void Initialize()
    {
        _shader = new ShaderProgram(Shaders.Vertex, Shaders.Fragment);
        _vertexBuffer = GL.GenBuffer();
        _indexBuffer = GL.GenBuffer();
        GL.Enable(EnableCap.DepthTest);
        GL.Enable(EnableCap.ProgramPointSize);
        GL.ClearColor(0.12f, 0.13f, 0.15f, 1f);
    }

    public void Upload(Mesh mesh)
    {
        ArgumentNullException.ThrowIfNull(mesh);
        EnsureInitialized();

        IReadOnlyList<Vector3D>? normals = mesh.VertexNormals;
        var data = new double[mesh.Vertices.Count * DoublesPerVertex];
        for (int i = 0; i < mesh.Vertices.Count; i++)
        {
            Point3D p = mesh.Vertices[i];
            Vector3D n = normals is null ? new Vector3D(0, 0, 1) : normals[i];
            int o = i * DoublesPerVertex;
            data[o] = p.X; data[o + 1] = p.Y; data[o + 2] = p.Z;
            data[o + 3] = n.X; data[o + 4] = n.Y; data[o + 5] = n.Z;
        }

        var indices = new List<uint>(mesh.Polygons.Count * 3);
        foreach (Polygon polygon in mesh.Polygons)
        {
            IReadOnlyList<int> v = polygon.VertexIndices;
            for (int k = 1; k < v.Count - 1; k++)        // веерная триангуляция
            {
                indices.Add((uint)v[0]);
                indices.Add((uint)v[k]);
                indices.Add((uint)v[k + 1]);
            }
        }

        GL.BindBuffer(BufferTarget.ArrayBuffer, _vertexBuffer);
        GL.BufferData(BufferTarget.ArrayBuffer, data.Length * sizeof(double), data, BufferUsageHint.StaticDraw);
        GL.BindBuffer(BufferTarget.ElementArrayBuffer, _indexBuffer);
        GL.BufferData(BufferTarget.ElementArrayBuffer, indices.Count * sizeof(uint), indices.ToArray(), BufferUsageHint.StaticDraw);
        GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
        GL.BindBuffer(BufferTarget.ElementArrayBuffer, 0);

        _vertexCount = mesh.Vertices.Count;
        _indexCount = indices.Count;
        if (_vertexCount > 0)
        {
            var (min, max) = mesh.GetBounds();
            _depthMin = -max.Z;
            _depthMax = -min.Z;
        }
    }

    public void Clear()
    {
        _vertexCount = 0;
        _indexCount = 0;
    }

    public void Render(OrbitCamera camera, RenderSettings settings, int width, int height)
    {
        EnsureInitialized();
        GL.Viewport(0, 0, Math.Max(width, 1), Math.Max(height, 1));
        GL.Clear(ClearBufferMask.ColorBufferBit | ClearBufferMask.DepthBufferBit);

        GL.MatrixMode(MatrixMode.Projection);
        Matrix4d projection = camera.ProjectionMatrix(width / (double)Math.Max(height, 1));
        GL.LoadMatrix(ref projection);
        GL.MatrixMode(MatrixMode.Modelview);
        Matrix4d view = camera.ViewMatrix;
        GL.LoadMatrix(ref view);

        if (HasMesh) DrawMesh(settings);
        if (settings.ShowAxes) DrawAxes(camera);
    }

    public System.Drawing.Bitmap Capture(int width, int height)
    {
        var bitmap = new System.Drawing.Bitmap(width, height, System.Drawing.Imaging.PixelFormat.Format32bppArgb);
        var rect = new System.Drawing.Rectangle(0, 0, width, height);
        var bits = bitmap.LockBits(rect, System.Drawing.Imaging.ImageLockMode.WriteOnly, bitmap.PixelFormat);
        GL.PixelStore(PixelStoreParameter.PackAlignment, 4);
        GL.ReadPixels(0, 0, width, height, PixelFormat.Bgra, PixelType.UnsignedByte, bits.Scan0);
        bitmap.UnlockBits(bits);
        bitmap.RotateFlip(System.Drawing.RotateFlipType.RotateNoneFlipY); // OpenGL хранит строки снизу вверх
        return bitmap;
    }

    private void DrawMesh(RenderSettings settings)
    {
        ShaderProgram shader = _shader!;
        shader.Use();
        shader.Set("uDepthMin", (float)_depthMin);
        shader.Set("uDepthMax", (float)_depthMax);
        shader.Set("uColorByDepth", settings.ColorByDepth ? 1 : 0);

        GL.BindBuffer(BufferTarget.ArrayBuffer, _vertexBuffer);
        GL.EnableClientState(ArrayCap.VertexArray);
        GL.EnableClientState(ArrayCap.NormalArray);
        GL.VertexPointer(3, VertexPointerType.Double, Stride, IntPtr.Zero);
        GL.NormalPointer(NormalPointerType.Double, Stride, (IntPtr)(3 * sizeof(double)));

        switch (settings.Mode)
        {
            case RenderMode.Points:
                shader.Set("uLighting", 0);
                shader.Set("uBaseColor", 0.85f, 0.88f, 0.92f);
                GL.PointSize(settings.PointSize);
                GL.DrawArrays(PrimitiveType.Points, 0, _vertexCount);
                break;

            case RenderMode.Wireframe:
                shader.Set("uLighting", 0);
                shader.Set("uBaseColor", 0.55f, 0.80f, 0.95f);
                DrawTriangles(PolygonMode.Line);
                break;

            default:
                shader.Set("uLighting", (int)settings.Lighting);
                shader.Set("uBaseColor", 0.78f, 0.78f, 0.80f);
                DrawTriangles(PolygonMode.Fill);
                break;
        }

        GL.DisableClientState(ArrayCap.NormalArray);
        GL.DisableClientState(ArrayCap.VertexArray);
        GL.BindBuffer(BufferTarget.ArrayBuffer, 0);
        GL.UseProgram(0);
    }

    private void DrawTriangles(PolygonMode mode)
    {
        GL.PolygonMode(TriangleFace.FrontAndBack, mode);
        GL.BindBuffer(BufferTarget.ElementArrayBuffer, _indexBuffer);
        GL.DrawElements(PrimitiveType.Triangles, _indexCount, DrawElementsType.UnsignedInt, IntPtr.Zero);
        GL.BindBuffer(BufferTarget.ElementArrayBuffer, 0);
        GL.PolygonMode(TriangleFace.FrontAndBack, PolygonMode.Fill);
    }

    private static void DrawAxes(OrbitCamera camera)
    {
        Vector3d o = camera.Target;
        double len = camera.SceneRadius * 0.35;
        GL.LineWidth(2f);
        GL.Begin(PrimitiveType.Lines);
        GL.Color3(1.0, 0.3, 0.3); GL.Vertex3(o); GL.Vertex3(o + Vector3d.UnitX * len);
        GL.Color3(0.3, 1.0, 0.3); GL.Vertex3(o); GL.Vertex3(o + Vector3d.UnitY * len);
        GL.Color3(0.4, 0.6, 1.0); GL.Vertex3(o); GL.Vertex3(o + Vector3d.UnitZ * len);
        GL.End();
        GL.LineWidth(1f);
    }

    private void EnsureInitialized()
    {
        if (_shader is null) throw new InvalidOperationException("Сначала вызовите Initialize().");
    }

    public void Dispose()
    {
        _shader?.Dispose();
        _shader = null;
        if (_vertexBuffer != 0) GL.DeleteBuffer(_vertexBuffer);
        if (_indexBuffer != 0) GL.DeleteBuffer(_indexBuffer);
        _vertexBuffer = _indexBuffer = 0;
    }
}
