using DepthMap.Core.Geometry;

namespace DepthMap.App;

internal sealed class SurfaceLighting
{
    private readonly Lab4Config _config;
    private readonly Vector3D _light;
    private readonly Vector3D _view;
    private readonly Vector3D _half;
    private readonly double _a, _b;

    public SurfaceLighting(Lab4Config config, Vector3D view)
    {
        _config = config;
        _view = view;
        _light = Lab4Config.Vector(config.Light.Direction).Normalized();
        _half = (_light + view).Normalized();
        double sigma = config.ReflectionModel.RoughnessDegrees * Math.PI / 180;
        double variance = sigma * sigma;
        _a = 1 - 0.5 * variance / (variance + 0.33);
        _b = 0.45 * variance / (variance + 0.09);
    }

    public int Shade(Vector3D normal)
    {
        var material = _config.ReflectionModel;
        double nl = Math.Clamp(Vector3D.Dot(normal, _light), 0, 1);
        double nv = Math.Clamp(Vector3D.Dot(normal, _view), 0, 1);
        double diffuse = material.Diffuse * nl;
        double specular = 0;
        if (nl > 0 && nv > 0)
        {
            if (material.Type == "blinn_phong")
                specular = material.Specular * Math.Pow(Math.Clamp(Vector3D.Dot(normal, _half), 0, 1),
                    material.Shininess);
            if (material.Type == "oren_nayar")
            {
                double sinLight = Math.Sqrt(1 - nl * nl);
                double sinView = Math.Sqrt(1 - nv * nv);
                double cosAzimuth = sinLight * sinView > 1e-10
                    ? Math.Clamp((Vector3D.Dot(_light, _view) - nl * nv) / (sinLight * sinView), 0, 1)
                    : 0;
                double sinAlpha = Math.Max(sinLight, sinView);
                double tanBeta = Math.Min(sinLight, sinView) / Math.Max(1e-10, Math.Max(nl, nv));
                diffuse *= _a + _b * cosAzimuth * sinAlpha * tanBeta;
            }
        }
        else if (material.Type == "oren_nayar")
            diffuse *= _a;

        var color = _config.Render.MaterialColor;
        int Channel(int i) => (int)Math.Round(Math.Clamp(
            (color[i] * diffuse + 255 * specular) * (_config.Light.Color[i] / 255.0) *
            _config.Light.Intensity, 0, 255));
        return Pack(Channel(0), Channel(1), Channel(2));
    }

    public static int Pack(int red, int green, int blue) =>
        unchecked((int)0xff000000) | (red << 16) | (green << 8) | blue;
}
