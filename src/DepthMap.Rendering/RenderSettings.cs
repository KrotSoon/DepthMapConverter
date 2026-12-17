namespace DepthMap.Rendering;

// Способ отображения модели
public enum RenderMode
{
    Points,     // облако точек
    Wireframe,  // каркас
    Solid,      // закрашенная оболочка
}

// Модель освещения при закраске граней
public enum LightingModel
{
    None,
    Lambert,
    BlinnPhong,
}

public sealed class RenderSettings
{
    public RenderMode Mode { get; set; } = RenderMode.Solid;
    public LightingModel Lighting { get; set; } = LightingModel.BlinnPhong;
    public bool ColorByDepth { get; set; }
    public bool ShowAxes { get; set; } = true;
    public float PointSize { get; set; } = 2f;
}
