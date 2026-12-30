using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Modules;

/// <summary>Tránsitos para un instante respecto a una carta natal.</summary>
public sealed class Transits
{
    internal Transits(Chart sky, ChartPoint[] pointsInNatalHouses, Aspect[] aspectsToNatal)
    {
        Sky = sky;
        PointsInNatalHouses = pointsInNatalHouses;
        AspectsToNatal = aspectsToNatal;
    }

    /// <summary>Carta geocéntrica del instante (sin casas propias).</summary>
    public Chart Sky { get; }

    /// <summary>Posiciones del tránsito con la casa natal en la que caen.</summary>
    public ChartPoint[] PointsInNatalHouses { get; }

    /// <summary><see cref="Aspect.First"/> = cuerpo en tránsito, <see cref="Aspect.Second"/> = cuerpo natal.</summary>
    public Aspect[] AspectsToNatal { get; }
}
