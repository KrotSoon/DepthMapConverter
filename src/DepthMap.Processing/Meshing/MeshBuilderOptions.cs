namespace DepthMap.Processing.Meshing;

// Параметры построения полигональной сетки по карте глубины
public sealed record MeshBuilderOptions
{
    public double MaxDepthJump { get; init; } = double.PositiveInfinity;

    public bool FillPartialCells { get; init; } = true;

    public static MeshBuilderOptions Default { get; } = new();
}
