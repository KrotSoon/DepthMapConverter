using DepthMap.Core.Maps;

namespace DepthMap.Input;

// Источник карты глубины
public interface IDepthMapSource
{
    string Description { get; }

    DepthMapData Load();
}
