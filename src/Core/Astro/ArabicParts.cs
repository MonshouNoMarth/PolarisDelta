namespace PolarisDelta.Core.Astro;

/// <summary>Partes (lotes) calculadas a partir de longitudes eclípticas.</summary>
public static class ArabicParts
{
    /// <summary>
    /// Carta diurna si el Sol está sobre el horizonte, es decir, en las casas VII–XII: el arco eclíptico
    /// desde el Ascendente hasta el Sol, medido en sentido directo, es mayor que 180°.
    /// </summary>
    public static bool IsDayChart(double sunLongitude, double ascendant) =>
        AngleMath.Normalize360(sunLongitude - ascendant) > 180.0;

    /// <summary>Parte de la Fortuna: diurna ASC + Luna − Sol; nocturna ASC + Sol − Luna.</summary>
    public static double PartOfFortune(double ascendant, double sunLongitude, double moonLongitude)
    {
        return IsDayChart(sunLongitude, ascendant)
            ? AngleMath.Normalize360(ascendant + moonLongitude - sunLongitude)
            : AngleMath.Normalize360(ascendant + sunLongitude - moonLongitude);
    }
}
