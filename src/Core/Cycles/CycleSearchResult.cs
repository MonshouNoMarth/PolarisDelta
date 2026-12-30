using System;

namespace PolarisDelta.Core.Cycles;

/// <summary>Resultado de <see cref="CycleSearch.Run"/>: eventos ordenados por instante y resumen.</summary>
public sealed class CycleSearchResult
{
    internal CycleSearchResult(CycleQuery query, CycleEvent[] events, int seriesCount, int repeatedSeriesCount,
        double maxResidualArcsec, bool truncated, TimeSpan elapsed, int stationCount = 0)
    {
        StationCount = stationCount;
        Query = query;
        Events = events;
        SeriesCount = seriesCount;
        RepeatedSeriesCount = repeatedSeriesCount;
        MaxResidualArcsec = maxResidualArcsec;
        Truncated = truncated;
        Elapsed = elapsed;
    }

    public CycleQuery Query { get; }

    /// <summary>Eventos en orden cronológico.</summary>
    public CycleEvent[] Events { get; }

    /// <summary>Series distintas (un aspecto con sus pasadas repetidas cuenta como una).</summary>
    public int SeriesCount { get; }

    /// <summary>Series con más de una pasada (repetidas por retrogradación).</summary>
    public int RepeatedSeriesCount { get; }

    /// <summary>Estaciones que tocan un aspecto sin cruzarlo entre los eventos devueltos.</summary>
    public int StationCount { get; }

    /// <summary>Mayor |fase − ángulo| de los cruces devueltos (sin las estaciones), en segundos de arco.</summary>
    public double MaxResidualArcsec { get; }

    /// <summary>
    /// Había más de <see cref="CycleSearch.MaxEvents"/> eventos: se devuelven los primeros en el tiempo y
    /// <see cref="SeriesCount"/> cuenta todas las series encontradas.
    /// </summary>
    public bool Truncated { get; }

    public TimeSpan Elapsed { get; }
}
