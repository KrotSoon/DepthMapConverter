using OpenTK.Graphics.OpenGL;

namespace DepthMap.Rendering;

// Шейдерная программа OpenGL
internal sealed class ShaderProgram : IDisposable
{
    private readonly Dictionary<string, int> _locations = new();

    public ShaderProgram(string vertexSource, string fragmentSource)
    {
        int vs = Compile(ShaderType.VertexShader, vertexSource);
        int fs = Compile(ShaderType.FragmentShader, fragmentSource);

        Handle = GL.CreateProgram();
        GL.AttachShader(Handle, vs);
        GL.AttachShader(Handle, fs);
        GL.LinkProgram(Handle);
        GL.GetProgram(Handle, GetProgramParameterName.LinkStatus, out int ok);
        GL.DeleteShader(vs);
        GL.DeleteShader(fs);
        if (ok == 0)
            throw new InvalidOperationException("Ошибка компоновки шейдеров: " + GL.GetProgramInfoLog(Handle));
    }

    public int Handle { get; private set; }

    public void Use() => GL.UseProgram(Handle);

    public void Set(string name, int value) => GL.Uniform1(Location(name), value);
    public void Set(string name, float value) => GL.Uniform1(Location(name), value);
    public void Set(string name, float x, float y, float z) => GL.Uniform3(Location(name), x, y, z);

    public void Dispose()
    {
        if (Handle != 0) GL.DeleteProgram(Handle);
        Handle = 0;
    }

    private int Location(string name)
    {
        if (!_locations.TryGetValue(name, out int location))
            _locations[name] = location = GL.GetUniformLocation(Handle, name);
        return location;
    }

    private static int Compile(ShaderType type, string source)
    {
        int shader = GL.CreateShader(type);
        GL.ShaderSource(shader, source);
        GL.CompileShader(shader);
        GL.GetShader(shader, ShaderParameter.CompileStatus, out int ok);
        if (ok == 0)
        {
            string log = GL.GetShaderInfoLog(shader);
            GL.DeleteShader(shader);
            throw new InvalidOperationException($"Ошибка компиляции шейдера {type}: {log}");
        }
        return shader;
    }
}
