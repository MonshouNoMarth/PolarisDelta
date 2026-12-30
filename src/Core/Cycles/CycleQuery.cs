using System;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Cycles;

/// <summary>
/// Parámetros de una búsqueda de ciclos: cuerpos en tránsito, puntos de referencia, aspectos y rango.
/// </summary>
/// <remarks>
/// <para>Se buscan todos los pares tránsito → referencia fija (cuerpos natales, ASC/MC natales y comienzos de
/// signo) y, si <see cref="IncludeTransitPairs"/>, los pares entre los propios tránsitos (ciclos mundanos como
/// Júpiter–Saturno). Cada aspecto distinto de la conjunción y la oposición se busca en sus dos fases (p. ej.
/// cuadratura creciente 90° y menguante 270°).</para>
/// <para>Las ingresiones (<see cref="Ingresses"/>) son solo cruces (fase 0°) del comienzo de cada signo en el
/// zodiaco de la búsqueda: en sideral, 0° Aries sideral del instante. No usan <see cref="Aspects"/>.</para>
/// </remarks>
public sealed class CycleQuery
{
    /// <summary>Rango máximo admitido (días): 200 años.</summary>
    public const double MaxSpanDays = 200 * 365.25;

    public CelestialBody[] TransitBodies { get; init; } = [];

    /// <summary>Puntos natales de referencia; requieren <see cref="NatalJulianDayUt"/>.</summary>
    public CelestialBody[] NatalBodies { get; init; } = [];

    /// <summary>Ángulos natales de referencia; requieren <see cref="NatalJulianDayUt"/> y
    /// <see cref="NatalLocation"/>.</summary>
    public ChartAngle[] NatalAngles { get; init; } = [];

    /// <summary>Instante natal (día juliano UT) en que se calculan los puntos natales.</summary>
    public double? NatalJulianDayUt { get; init; }

    /// <summary>Lugar de nacimiento, para el ASC y el MC natales.</summary>
    public GeoLocation? NatalLocation { get; init; }

    /// <summary>Comienzos de signo que se buscan como ingresiones de cada cuerpo en tránsito.</summary>
    public IngressPoints Ingresses { get; init; }

    /// <summary>Incluye los ciclos entre los cuerpos en tránsito.</summary>
    public bool IncludeTransitPairs { get; init; }

    public AspectType[] Aspects { get; init; } = [];

    /// <summary>Orbe máximo (grados) de las estaciones que tocan un aspecto sin cruzarlo; 0 = no se buscan.</summary>
    public double StationOrb { get; init; }

    /// <summary>Orbe de estaciones máximo admitido (grados).</summary>
    public const double MaxStationOrb = 10;

    public double StartJd { get; init; }

    public double EndJd { get; init; }

    /// <summary>
    /// Zodiaco de las longitudes. Entre dos tránsitos el instante no depende de él (se resta la misma ayanamsa a
    /// ambos); respecto a un punto natal sí, porque la ayanamsa del nacimiento no es la del tránsito.
    /// </summary>
    public ZodiacSettings Zodiac { get; init; } = ZodiacSettings.Tropical;

    /// <summary>Número de comienzos de signo de <see cref="Ingresses"/>.</summary>
    public int IngressCount => IngressCountOf(Ingresses);

    /// <summary>Pares que usan <see cref="Aspects"/>: tránsito → punto natal y entre tránsitos.</summary>
    public int AspectPairCount
    {
        get
        {
            int n = TransitBodies.Length;
            return n * (NatalBodies.Length + NatalAngles.Length) + (IncludeTransitPairs ? n * (n - 1) / 2 : 0);
        }
    }

    /// <summary>Número de pares que recorrerá la búsqueda (incluye cada cuerpo con cada comienzo de signo).</summary>
    public int PairCount => AspectPairCount + TransitBodies.Length * IngressCount;

    /// <summary>Mensaje de error si la consulta no se puede ejecutar; null si es válida.</summary>
    public string? Validate()
    {
        if (TransitBodies.Length == 0) return "Elige al menos un cuerpo en tránsito.";
        if (PairCount == 0)
            return NatalBodies.Length == 0 && NatalAngles.Length == 0 && !IncludeTransitPairs
                ? "Elige al menos un punto natal, las ingresiones o los ciclos entre tránsitos."
                : "Con un solo cuerpo en tránsito no hay ciclos entre tránsitos: elige otro o un punto natal.";
        if (AspectPairCount > 0 && Aspects.Length == 0) return "Elige al menos un aspecto.";
        if ((NatalBodies.Length > 0 || NatalAngles.Length > 0) && NatalJulianDayUt is null)
            return "Falta la carta natal de referencia.";
        if (NatalAngles.Length > 0 && NatalLocation is null) return "Falta el lugar natal para el ASC y el MC.";
        if (double.IsNaN(StationOrb) || StationOrb < 0 || StationOrb > MaxStationOrb)
            return "El orbe de las estaciones debe estar entre 0° y 10°.";
        if (double.IsNaN(StartJd) || double.IsNaN(EndJd) || EndJd <= StartJd)
            return "La fecha final debe ser posterior a la inicial.";
        if (EndJd - StartJd > MaxSpanDays) return "El rango máximo es de 200 años.";
        if (HasDuplicates(TransitBodies) || HasDuplicates(NatalBodies)) return "Cuerpo repetido en la selección.";
        if (NatalAngles.Length == 2 && NatalAngles[0] == NatalAngles[1]) return "Ángulo repetido en la selección.";
        if (NatalAngles.Length > 2) return "Ángulo repetido en la selección.";
        return null;
    }

    /// <summary>Número de comienzos de signo de cada modo de ingresión.</summary>
    public static int IngressCountOf(IngressPoints points) => points switch
    {
        IngressPoints.Cardinal => 4,
        IngressPoints.AllSigns => 12,
        _ => 0,
    };

    /// <summary>Signo del comienzo <paramref name="index"/> (0-based) de un modo de ingresión.</summary>
    public static ZodiacSign IngressSign(IngressPoints points, int index) =>
        points == IngressPoints.Cardinal ? (ZodiacSign)(3 * index) : (ZodiacSign)index;

    /// <summary>Ángulos de fase (grados) de un aspecto: la conjunción y la oposición tienen uno; el resto, dos.</summary>
    public static int PhaseAngles(AspectType aspect, Span<double> destination)
    {
        switch (aspect)
        {
            case AspectType.Conjunction:
                destination[0] = 0;
                return 1;
            case AspectType.Opposition:
                destination[0] = 180;
                return 1;
            default:
                double angle = aspect switch
                {
                    AspectType.Sextile => 60,
                    AspectType.Square => 90,
                    AspectType.Trine => 120,
                    _ => throw new ArgumentOutOfRangeException(nameof(aspect), aspect, null),
                };
                destination[0] = angle;
                destination[1] = 360 - angle;
                return 2;
        }
    }

    private static bool HasDuplicates(CelestialBody[] bodies)
    {
        for (int i = 0; i < bodies.Length; i++)
        for (int j = i + 1; j < bodies.Length; j++)
            if (bodies[i] == bodies[j]) return true;
        return false;
    }
}
