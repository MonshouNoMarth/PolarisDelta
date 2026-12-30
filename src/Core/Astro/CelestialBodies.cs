namespace PolarisDelta.Core.Astro;

/// <summary>Conjuntos predefinidos de cuerpos (arrays compartidos de solo lectura por convención).</summary>
public static class CelestialBodies
{
    /// <summary>Sol a Plutón.</summary>
    public static readonly CelestialBody[] Planets =
    [
        CelestialBody.Sun, CelestialBody.Moon, CelestialBody.Mercury, CelestialBody.Venus, CelestialBody.Mars,
        CelestialBody.Jupiter, CelestialBody.Saturn, CelestialBody.Uranus, CelestialBody.Neptune, CelestialBody.Pluto,
    ];

    /// <summary>Planetas, nodos, Lilith y Eris.</summary>
    public static readonly CelestialBody[] All =
    [
        CelestialBody.Sun, CelestialBody.Moon, CelestialBody.Mercury, CelestialBody.Venus, CelestialBody.Mars,
        CelestialBody.Jupiter, CelestialBody.Saturn, CelestialBody.Uranus, CelestialBody.Neptune, CelestialBody.Pluto,
        CelestialBody.TrueNode, CelestialBody.MeanNode, CelestialBody.MeanLilith, CelestialBody.TrueLilith,
        CelestialBody.Eris,
    ];

    /// <summary>Cuerpos entre los que se buscan aspectos por defecto (planetas + nodo verdadero).</summary>
    public static readonly CelestialBody[] AspectDefault =
    [
        CelestialBody.Sun, CelestialBody.Moon, CelestialBody.Mercury, CelestialBody.Venus, CelestialBody.Mars,
        CelestialBody.Jupiter, CelestialBody.Saturn, CelestialBody.Uranus, CelestialBody.Neptune, CelestialBody.Pluto,
        CelestialBody.TrueNode,
    ];
}
