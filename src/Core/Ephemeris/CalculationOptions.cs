using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Ephemeris;

/// <summary>Opciones de un cálculo de posición: zodiaco y, opcionalmente, observador topocéntrico.</summary>
public readonly struct CalculationOptions
{
    public CalculationOptions(ZodiacSettings zodiac, GeoLocation? topocentric = null)
    {
        Zodiac = zodiac;
        Topocentric = topocentric;
    }

    public ZodiacSettings Zodiac { get; }

    /// <summary>Si tiene valor, posiciones topocéntricas para ese observador; si no, geocéntricas.</summary>
    public GeoLocation? Topocentric { get; }

    public static CalculationOptions Geocentric(ZodiacSettings zodiac) => new(zodiac);
}
