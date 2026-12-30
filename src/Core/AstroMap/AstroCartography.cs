using System;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.AstroMap;

/// <summary>
/// Geometría de la astrocartografía (líneas de ángulo <i>in mundo</i>): dados la ascensión recta α, la declinación
/// δ de un cuerpo y el tiempo sidéreo aparente de Greenwich θ, los lugares de la Tierra donde el cuerpo está en el
/// meridiano o en el horizonte geométrico (altura verdadera 0°, sin refracción ni paralaje).
/// </summary>
/// <remarks>
/// <para>Con la longitud geográfica λ positiva al este, el ángulo horario es H = θ + λ − α. Meridiano superior
/// (MC): H = 0 → λ = α − θ; inferior (IC): λ = α − θ + 180°.</para>
/// <para>Horizonte: cos H₀ = −tan φ · tan δ. El cuerpo sale en H = −H₀ (λ = α − θ − H₀) y se pone en H = +H₀
/// (λ = α − θ + H₀). Solo hay salida y puesta para |φ| &lt; 90° − |δ|; en ese límite H₀ es 0° o 180° y las curvas
/// del ascendente y del descendente se unen.</para>
/// <para>Las coordenadas son las ecuatoriales aparentes de la fecha y no dependen del zodiaco: las líneas son las
/// mismas en tropical y en sideral. Sin asignaciones.</para>
/// </remarks>
public static class AstroCartography
{
    /// <summary>Paso en H₀ del muestreo de las curvas de horizonte (grados).</summary>
    public const double HourAngleStep = 2.0;

    /// <summary>Paso en latitud del muestreo de las curvas de horizonte (grados).</summary>
    public const double LatitudeStep = 1.0;

    /// <summary>Puntos máximos de una curva de horizonte con los pasos por defecto.</summary>
    public const int MaxCurvePoints = 91 + 179 + 2;

    private const double DegToRad = Math.PI / 180.0;

    /// <summary>Longitud geográfica (−180°, 180°] donde el cuerpo culmina.</summary>
    public static double MidheavenLongitude(double rightAscension, double siderealTime) =>
        AngleMath.Normalize180(rightAscension - siderealTime);

    /// <summary>Longitud geográfica (−180°, 180°] donde el cuerpo pasa por el meridiano inferior.</summary>
    public static double ImumCoeliLongitude(double rightAscension, double siderealTime) =>
        AngleMath.Normalize180(rightAscension - siderealTime + 180.0);

    /// <summary>
    /// Longitud geográfica donde el cuerpo sale (<paramref name="rising"/>) o se pone a la latitud
    /// <paramref name="latitude"/>. False si a esa latitud es circumpolar o no llega a salir.
    /// </summary>
    public static bool TryHorizonLongitude(double rightAscension, double declination, double siderealTime,
        double latitude, bool rising, out double longitude)
    {
        double cosH = -Math.Tan(latitude * DegToRad) * Math.Tan(declination * DegToRad);
        if (cosH < -1 || cosH > 1 || Math.Abs(latitude) >= 90)
        {
            longitude = double.NaN;
            return false;
        }

        double h0 = Math.Acos(cosH) / DegToRad;
        longitude = AngleMath.Normalize180(rightAscension - siderealTime + (rising ? -h0 : h0));
        return true;
    }

    /// <summary>
    /// Curva completa del horizonte de un cuerpo: para cada punto, latitud y longitudes de salida (ascendente) y de
    /// puesta (descendente), ordenadas de un extremo al otro de la curva (H₀ creciente). Mezcla un muestreo uniforme
    /// en H₀ (densidad cerca de los extremos, donde la curva gira) con uno uniforme en latitud (densidad donde la
    /// curva es casi vertical, con δ pequeña). Incluye los extremos exactos (H₀ = 0° y 180°), donde ambas curvas se
    /// unen. Con δ = 0 las curvas son los meridianos α − θ ∓ 90°.
    /// </summary>
    /// <returns>Puntos escritos (como mucho <see cref="MaxCurvePoints"/>).</returns>
    public static int HorizonCurve(double rightAscension, double declination, double siderealTime,
        Span<double> latitudes, Span<double> rising, Span<double> setting)
    {
        int capacity = Math.Min(latitudes.Length, Math.Min(rising.Length, setting.Length));
        double baseLon = rightAscension - siderealTime;
        double tanDec = Math.Tan(declination * DegToRad);

        if (Math.Abs(tanDec) < 1e-12)
        {
            int m = 0;
            for (int k = 0; k < 2 && m < capacity; k++, m++)
            {
                latitudes[m] = k == 0 ? -90 : 90;
                rising[m] = AngleMath.Normalize180(baseLon - 90);
                setting[m] = AngleMath.Normalize180(baseLon + 90);
            }

            return m;
        }

        double limit = 90.0 - Math.Abs(declination);
        int hSamples = (int)Math.Round(180.0 / HourAngleStep);
        int latMax = (int)Math.Ceiling(limit / LatitudeStep) - 1;

        // Latitudes del muestreo uniforme en el orden en que crece H₀: crecientes si δ > 0, decrecientes si δ < 0.
        double direction = declination > 0 ? 1 : -1;
        int latIndex = -latMax;
        int hIndex = 0;
        int n = 0;
        while (n < capacity && (hIndex <= hSamples || latIndex <= latMax))
        {
            double hFromGrid = hIndex <= hSamples ? Math.Min(hIndex * HourAngleStep, 180.0) : double.PositiveInfinity;
            double latFromGrid = direction * latIndex * LatitudeStep;
            double hFromLat = latIndex <= latMax
                ? Math.Acos(Math.Clamp(-Math.Tan(latFromGrid * DegToRad) * tanDec, -1, 1)) / DegToRad
                : double.PositiveInfinity;

            double h0;
            double lat;
            if (hFromGrid <= hFromLat)
            {
                h0 = hFromGrid;
                lat = Math.Atan(-Math.Cos(h0 * DegToRad) / tanDec) / DegToRad;
                hIndex++;
                if (hFromGrid == hFromLat) latIndex++;
            }
            else
            {
                h0 = hFromLat;
                lat = latFromGrid;
                latIndex++;
            }

            latitudes[n] = lat;
            rising[n] = AngleMath.Normalize180(baseLon - h0);
            setting[n] = AngleMath.Normalize180(baseLon + h0);
            n++;
        }

        return n;
    }
}
