using DepthMap.Core.Geometry;
using DepthMap.Core.Maps;

namespace DepthMap.Pipeline;

// Результат работы конвейера
public sealed record ConversionResult(
    string SourceDescription,
    string SourceTag,
    DepthMapData Map,
    DepthMapStatistics Statistics,
    Mesh Mesh,
    IReadOnlyList<(string Stage, TimeSpan Duration)> StageTimes);
