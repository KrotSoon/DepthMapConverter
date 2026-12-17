using DepthMap.Core.Geometry;
using OpenTK.Mathematics;
using OpenTK.Windowing.Common;
using OpenTK.GLControl;

namespace DepthMap.Rendering;

// Элемент управления Windows Forms для просмотра полигональной модели
public sealed class MeshViewControl : UserControl
{
    private readonly GLControl _gl;
    private readonly MeshRenderer _renderer = new();
    private Mesh? _pendingMesh;
    private bool _initialized;
    private Point _lastMouse;
    private MouseButtons _dragButton;

    public MeshViewControl()
    {
        _gl = new GLControl(new GLControlSettings
        {
            API = ContextAPI.OpenGL,
            APIVersion = new Version(3, 3),
            Profile = ContextProfile.Compatability,
            Flags = ContextFlags.Default,
        })
        {
            Dock = DockStyle.Fill,
        };
        Controls.Add(_gl);

        _gl.Load += (_, _) => InitializeGl();
        _gl.Paint += (_, _) => RenderFrame();
        _gl.Resize += (_, _) => _gl.Invalidate();
        _gl.MouseDown += OnGlMouseDown;
        _gl.MouseUp += (_, _) => _dragButton = MouseButtons.None;
        _gl.MouseMove += OnGlMouseMove;
        _gl.MouseWheel += (_, e) => { Camera.Zoom(e.Delta > 0 ? 0.88 : 1 / 0.88); _gl.Invalidate(); };
    }

    public OrbitCamera Camera { get; } = new();

    public RenderSettings Settings { get; } = new();

    public string GlInfo { get; private set; } = "";

    public void ShowMesh(Mesh? mesh, bool resetCamera = true)
    {
        if (mesh is not null && mesh.Vertices.Count > 0 && resetCamera)
        {
            var (min, max) = mesh.GetBounds();
            Camera.Frame(new Vector3d(min.X, min.Y, min.Z), new Vector3d(max.X, max.Y, max.Z));
        }

        if (!_initialized) { _pendingMesh = mesh; return; }

        _gl.MakeCurrent();
        if (mesh is null) _renderer.Clear(); else _renderer.Upload(mesh);
        _gl.Invalidate();
    }

    public new void Invalidate() => _gl.Invalidate();

    public Bitmap CaptureImage()
    {
        if (!_initialized) throw new InvalidOperationException("Контекст OpenGL ещё не создан.");
        _gl.MakeCurrent();
        _renderer.Render(Camera, Settings, _gl.ClientSize.Width, _gl.ClientSize.Height);
        return _renderer.Capture(_gl.ClientSize.Width, _gl.ClientSize.Height);
    }

    private void InitializeGl()
    {
        _gl.MakeCurrent();
        _renderer.Initialize();
        GlInfo = $"OpenGL {OpenTK.Graphics.OpenGL.GL.GetString(OpenTK.Graphics.OpenGL.StringName.Version)}, " +
                 OpenTK.Graphics.OpenGL.GL.GetString(OpenTK.Graphics.OpenGL.StringName.Renderer);
        _initialized = true;
        if (_pendingMesh is not null)
        {
            _renderer.Upload(_pendingMesh);
            _pendingMesh = null;
        }
    }

    private void RenderFrame()
    {
        if (!_initialized) return;
        _gl.MakeCurrent();
        _renderer.Render(Camera, Settings, _gl.ClientSize.Width, _gl.ClientSize.Height);
        _gl.SwapBuffers();
    }

    private void OnGlMouseDown(object? sender, MouseEventArgs e)
    {
        _dragButton = e.Button;
        _lastMouse = e.Location;
        _gl.Focus();
    }

    private void OnGlMouseMove(object? sender, MouseEventArgs e)
    {
        if (_dragButton == MouseButtons.None) return;
        int dx = e.X - _lastMouse.X, dy = e.Y - _lastMouse.Y;
        _lastMouse = e.Location;

        if (_dragButton == MouseButtons.Left)
            Camera.Rotate(-dx * 0.4, dy * 0.4);
        else if (_dragButton == MouseButtons.Right)
            Camera.Pan(dx / (double)Math.Max(_gl.ClientSize.Height, 1), dy / (double)Math.Max(_gl.ClientSize.Height, 1));
        _gl.Invalidate();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing && _initialized)
        {
            _gl.MakeCurrent();
            _renderer.Dispose();
        }
        base.Dispose(disposing);
    }
}
