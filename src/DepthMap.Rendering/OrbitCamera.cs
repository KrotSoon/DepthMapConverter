using OpenTK.Mathematics;

namespace DepthMap.Rendering;

// Орбитальная камера
public sealed class OrbitCamera
{
    private const double MinPitch = -89.0, MaxPitch = 89.0;

    public Vector3d Target { get; set; }

    public double Distance { get; set; } = 10;

    public double Yaw { get; set; }

    public double Pitch { get; set; }

    public double FieldOfView { get; set; } = 45;

    public double SceneRadius { get; private set; } = 1;

    public Vector3d Eye
    {
        get
        {
            double yaw = MathHelper.DegreesToRadians(Yaw), pitch = MathHelper.DegreesToRadians(Pitch);
            var dir = new Vector3d(Math.Cos(pitch) * Math.Sin(yaw), Math.Sin(pitch), Math.Cos(pitch) * Math.Cos(yaw));
            return Target + dir * Distance;
        }
    }

    public void Frame(Vector3d min, Vector3d max)
    {
        Target = (min + max) / 2;
        SceneRadius = Math.Max((max - min).Length / 2, 1e-6);
        Distance = SceneRadius / Math.Sin(MathHelper.DegreesToRadians(FieldOfView) / 2) * 1.1;
        Yaw = 0;
        Pitch = 0;
    }

    public void Rotate(double deltaYaw, double deltaPitch)
    {
        Yaw = (Yaw + deltaYaw) % 360;
        Pitch = Math.Clamp(Pitch + deltaPitch, MinPitch, MaxPitch);
    }

    public void Zoom(double factor) =>
        Distance = Math.Clamp(Distance * factor, SceneRadius * 0.05, SceneRadius * 50);

    public void Pan(double dx, double dy)
    {
        Vector3d forward = (Target - Eye).Normalized();
        Vector3d right = Vector3d.Cross(forward, Vector3d.UnitY).Normalized();
        Vector3d up = Vector3d.Cross(right, forward);
        double visibleHeight = 2 * Distance * Math.Tan(MathHelper.DegreesToRadians(FieldOfView) / 2);
        Target += (-right * dx + up * dy) * visibleHeight;
    }

    public Matrix4d ViewMatrix => Matrix4d.LookAt(Eye, Target, Vector3d.UnitY);

    public Matrix4d ProjectionMatrix(double aspect)
    {
        double near = Math.Max(Distance - SceneRadius * 2, Distance * 0.01);
        double far = Distance + SceneRadius * 2;
        return Matrix4d.CreatePerspectiveFieldOfView(MathHelper.DegreesToRadians(FieldOfView), aspect, near, far);
    }
}
