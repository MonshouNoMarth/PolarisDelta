using System;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Modules;

/// <summary>Parámetros de una carta. Inmutable; se construye en acciones puntuales del usuario.</summary>
public sealed record ChartRequest
{
    public ChartRequest(DateTime utc)
    {
        if (utc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("El instante debe ser DateTimeKind.Utc.", nameof(utc));
        Utc = utc;
    }

    public DateTime Utc { get; }

    public ZodiacSettings Zodiac { get; init; } = ZodiacSettings.Tropical;

    /// <summary>Lugar de la carta. Sin lugar no hay casas, Ascendente ni Parte de la Fortuna.</summary>
    public GeoLocation? Location { get; init; }

    /// <summary>Sistema de casas; requiere <see cref="Location"/>. Null = sin casas.</summary>
    public HouseSystem? HouseSystem { get; init; }

    /// <summary>Posiciones topocéntricas (paralaje para el observador en <see cref="Location"/>).</summary>
    public bool Topocentric { get; init; }

    public CelestialBody[] Bodies { get; init; } = CelestialBodies.All;

    /// <summary>Subconjunto de <see cref="Bodies"/> entre los que se buscan aspectos.</summary>
    public CelestialBody[] AspectBodies { get; init; } = CelestialBodies.AspectDefault;

    public AspectDefinition[] Aspects { get; init; } = AspectDefinition.Major;

    /// <summary>Estrellas fijas (nombres de <c>sefstars.txt</c>).</summary>
    public string[] FixedStars { get; init; } = [];

    /// <summary>Incluye las cuatro Estrellas Reales de Persia (<see cref="Stars.RoyalStars"/>) en un apartado propio.</summary>
    public bool RoyalStars { get; init; }
}
