using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Tests;

internal sealed record CycleReferenceEvent(double JulianDayUt, int Angle);

internal sealed record CycleReferenceCase(string Name, CelestialBody Transit, CelestialBody Target, bool Natal,
    int[] Angles, double StartJd, double EndJd, bool Lahiri, CycleReferenceEvent[] Events)
{
    public override string ToString() => Name;
}

/// <summary>Evento frente a una referencia fija: <c>Key</c> es el signo (0 = Aries) o el ángulo (0 = ASC, 1 = MC).</summary>
internal sealed record FixedReferenceEvent(double JulianDayUt, int Key, int Angle);

/// <summary>Caso con referencias fijas: <c>Kind</c> es "Cardinal", "AllSigns" o "Angles" (ASC y MC natales).</summary>
internal sealed record FixedReferenceCase(string Name, CelestialBody Transit, string Kind, int[] Angles,
    double StartJd, double EndJd, bool Lahiri, FixedReferenceEvent[] Events)
{
    public override string ToString() => Name;
}

/// <summary>Estación sin cruce: instante, referencia, ángulo y fase − ángulo (grados) en la estación.</summary>
internal sealed record StationReferenceEvent(double JulianDayUt, CelestialBody Target, int Angle, double Offset);

/// <summary>Caso de estaciones: un tránsito sobre varios puntos natales o sobre otro tránsito.</summary>
internal sealed record StationReferenceCase(string Name, CelestialBody Transit, CelestialBody[] Targets, bool Natal,
    int[] Angles, double Orb, double StartJd, double EndJd, bool Lahiri, StationReferenceEvent[] Events)
{
    public override string ToString() => Name;
}
