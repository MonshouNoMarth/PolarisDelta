namespace PolarisDelta.Core.Astro;

/// <summary>Cuerpos y puntos calculables. El valor numérico no es el código de Swiss Ephemeris.</summary>
public enum CelestialBody
{
    Sun,
    Moon,
    Mercury,
    Venus,
    Mars,
    Jupiter,
    Saturn,
    Uranus,
    Neptune,
    Pluto,
    MeanNode,
    TrueNode,
    /// <summary>Apogeo lunar medio (Lilith media).</summary>
    MeanLilith,
    /// <summary>Apogeo lunar osculador (Lilith verdadera).</summary>
    TrueLilith,
    /// <summary>(136199) Eris. Requiere ephe/ast136/s136199.se1.</summary>
    Eris,
}
