using System;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Timeline;

/// <summary>Configuración de un <see cref="SkyTimeline"/>. Inmutable; cambiarla implica crear otro timeline.</summary>
public sealed record SkyTimelineOptions
{
    /// <summary>Cuerpos precalculados.</summary>
    public CelestialBody[] Bodies { get; init; } = CelestialBodies.All;

    /// <summary>Subconjunto de <see cref="Bodies"/> entre los que se buscan aspectos.</summary>
    public CelestialBody[] AspectBodies { get; init; } = CelestialBodies.AspectDefault;

    public AspectDefinition[] Aspects { get; init; } = AspectDefinition.Major;

    /// <summary>Ayanamsa disponible para el modo sideral (el modo se elige al evaluar, sin recalcular).</summary>
    public Ayanamsa Ayanamsa { get; init; } = Ayanamsa.Lahiri;

    /// <summary>Lugar de las casas; null = sin casas (Mundial).</summary>
    public GeoLocation? HouseLocation { get; init; }

    public HouseSystem HouseSystem { get; init; } = HouseSystem.Placidus;

    /// <summary>Observador topocéntrico; null = geocéntrico.</summary>
    public GeoLocation? Topocentric { get; init; }

    /// <summary>Semiamplitud de la ventana precalculada (días a cada lado del centro).</summary>
    public double HalfSpanDays { get; init; } = 45;

    internal void Validate()
    {
        if (Bodies.Length == 0 || Bodies.Length > ChartFrame.MaxBodies)
            throw new ArgumentException($"Entre 1 y {ChartFrame.MaxBodies} cuerpos.", nameof(Bodies));
        if (!(HalfSpanDays > 0 && HalfSpanDays <= 400))
            throw new ArgumentOutOfRangeException(nameof(HalfSpanDays), HalfSpanDays, "Debe estar en (0, 400] días.");
    }
}
