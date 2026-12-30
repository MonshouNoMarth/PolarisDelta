using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Eclipses;

/// <summary>
/// Eclipse global calculado con Swiss Ephemeris (<c>swe_sol_eclipse_when_glob</c> / <c>swe_lun_eclipse_when</c>).
/// Los instantes son días julianos UT; un contacto que no se produce vale <see cref="double.NaN"/>.
/// </summary>
public readonly struct Eclipse
{
    internal Eclipse(EclipseKind kind, EclipseType type, bool central, double maximumJd, double beginJd, double endJd,
        double partialBeginJd, double partialEndJd, double totalBeginJd, double totalEndJd, double magnitude,
        double penumbralMagnitude, double maximumLatitude, double maximumLongitude, int sarosSeries, int sarosMember,
        double sunLongitude, double moonLongitude, double moonLatitude)
    {
        Kind = kind;
        Type = type;
        IsCentral = central;
        MaximumJd = maximumJd;
        BeginJd = beginJd;
        EndJd = endJd;
        PartialBeginJd = partialBeginJd;
        PartialEndJd = partialEndJd;
        TotalBeginJd = totalBeginJd;
        TotalEndJd = totalEndJd;
        Magnitude = magnitude;
        PenumbralMagnitude = penumbralMagnitude;
        MaximumLatitude = maximumLatitude;
        MaximumLongitude = maximumLongitude;
        SarosSeries = sarosSeries;
        SarosMember = sarosMember;
        SunLongitude = sunLongitude;
        MoonLongitude = moonLongitude;
        MoonLatitude = moonLatitude;
    }

    public EclipseKind Kind { get; }

    public EclipseType Type { get; }

    /// <summary>Solar: el eje de la sombra toca la Tierra (eclipse central). Lunar: siempre false.</summary>
    public bool IsCentral { get; }

    /// <summary>Máximo del eclipse (UT).</summary>
    public double MaximumJd { get; }

    /// <summary>Primer contacto en la Tierra: solar, comienzo de la fase parcial en algún lugar; lunar, entrada
    /// en la penumbra.</summary>
    public double BeginJd { get; }

    /// <summary>Último contacto (ver <see cref="BeginJd"/>).</summary>
    public double EndJd { get; }

    /// <summary>Lunar: entrada en la umbra (NaN si es penumbral). Solar: igual que <see cref="BeginJd"/>.</summary>
    public double PartialBeginJd { get; }

    public double PartialEndJd { get; }

    /// <summary>Comienzo de la totalidad (lunar) o de la fase central (solar); NaN si no la hay.</summary>
    public double TotalBeginJd { get; }

    public double TotalEndJd { get; }

    /// <summary>Solar: magnitud en el lugar del máximo. Lunar: magnitud umbral (negativa si es penumbral).</summary>
    public double Magnitude { get; }

    /// <summary>Lunar: magnitud penumbral. Solar: NaN.</summary>
    public double PenumbralMagnitude { get; }

    /// <summary>Solar: latitud geográfica del máximo (grados, norte positivo). Lunar: NaN.</summary>
    public double MaximumLatitude { get; }

    /// <summary>Solar: longitud geográfica del máximo (grados, este positivo). Lunar: NaN.</summary>
    public double MaximumLongitude { get; }

    /// <summary>Serie de Saros (0 si Swiss Ephemeris no la da).</summary>
    public int SarosSeries { get; }

    /// <summary>Número del eclipse dentro de su serie de Saros.</summary>
    public int SarosMember { get; }

    /// <summary>Longitud eclíptica del Sol en el máximo, en el zodiaco de la búsqueda.</summary>
    public double SunLongitude { get; }

    /// <summary>Longitud eclíptica de la Luna en el máximo, en el zodiaco de la búsqueda.</summary>
    public double MoonLongitude { get; }

    /// <summary>Latitud eclíptica de la Luna en el máximo (grados): su distancia al nodo.</summary>
    public double MoonLatitude { get; }
}
