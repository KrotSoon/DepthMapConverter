namespace DepthMap.Core.Geometry;

// Трёхмерный вектор с компонентами двойной точности (double)
public readonly record struct Vector3D(double X, double Y, double Z)
{
    public static Vector3D Zero => new(0, 0, 0);

    public double Length => Math.Sqrt(X * X + Y * Y + Z * Z);

    public static Vector3D operator +(Vector3D a, Vector3D b) => new(a.X + b.X, a.Y + b.Y, a.Z + b.Z);
    public static Vector3D operator -(Vector3D a, Vector3D b) => new(a.X - b.X, a.Y - b.Y, a.Z - b.Z);
    public static Vector3D operator *(Vector3D v, double k) => new(v.X * k, v.Y * k, v.Z * k);
    public static Vector3D operator /(Vector3D v, double k) => new(v.X / k, v.Y / k, v.Z / k);
    public static Vector3D operator -(Vector3D v) => new(-v.X, -v.Y, -v.Z);

    public static double Dot(Vector3D a, Vector3D b) => a.X * b.X + a.Y * b.Y + a.Z * b.Z;

    public static Vector3D Cross(Vector3D a, Vector3D b) => new(
        a.Y * b.Z - a.Z * b.Y,
        a.Z * b.X - a.X * b.Z,
        a.X * b.Y - a.Y * b.X);

    public Vector3D Normalized()
    {
        double len = Length;
        return len > 0 ? this / len : Zero;
    }

    public override string ToString() => FormattableString.Invariant($"[{X}; {Y}; {Z}]");
}
