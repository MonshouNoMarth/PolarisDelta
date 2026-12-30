using System;

namespace PolarisDelta.Core.Astro;

/// <summary>
/// Eclíptica media de J2000 respecto a la de la fecha. La «ayanamsa» J2000 de Swiss Ephemeris no es un desplazamiento en
/// longitud: proyecta las posiciones sobre la eclíptica fija de J2000, que se separa de la de la fecha ~47" por siglo.
/// </summary>
/// <remarks>
/// Precesión de la eclíptica y del ecuador de Capitaine, Wallace y Chapront (2003), adoptada como IAU 2006. Sin asignaciones.
/// </remarks>
internal static class J2000Ecliptic
{
    private const double ArcsecToRad = Math.PI / (180.0 * 3600.0);
    private const double DegToRad = Math.PI / 180.0;

    private static double Centuries(double jd) => (jd - 2451545.0) / 36525.0;

    /// <summary>Inclinación (grados) del ecuador medio de la fecha sobre la eclíptica de J2000 (ω_A).</summary>
    public static double Obliquity(double jd)
    {
        double t = Centuries(jd);
        return (84381.406 + t * (-0.025754 + t * (0.0512623 - t * 0.00772503))) / 3600.0;
    }

    /// <summary>
    /// Pasa una posición eclíptica de la fecha a la eclíptica de J2000 (longitud desde el equinoccio de J2000).
    /// </summary>
    /// <param name="ayanamsa">Ayanamsa J2000 del instante: la longitud de J2000 del punto vernal, cambiada de signo.</param>
    public static void FromDate(double jd, double ayanamsa, double longitude, double latitude, out double j2000Longitude,
        out double j2000Latitude)
    {
        double t = Centuries(jd);
        double p = t * (4.199094 + t * (0.1939873 - t * 0.00022466));
        double q = t * (-46.811015 + t * (0.0510283 + t * 0.00052413));
        double inclination = Math.Asin(Math.Sqrt(p * p + q * q) * ArcsecToRad);
        double node = Math.Atan2(p, q);
        double cosI = Math.Cos(inclination);
        double sinI = Math.Sin(inclination);

        // Punto vernal de la fecha medido desde el nodo: sobre la eclíptica de J2000 y, después, sobre la de la fecha.
        double projected = -ayanamsa * DegToRad - node;
        double vernal = Math.Atan2(Math.Sin(projected), Math.Cos(projected) * cosI);

        double w = vernal + longitude * DegToRad;
        double b = latitude * DegToRad;
        double x = Math.Cos(b) * Math.Cos(w);
        double y = Math.Cos(b) * Math.Sin(w) * cosI - Math.Sin(b) * sinI;
        double z = Math.Cos(b) * Math.Sin(w) * sinI + Math.Sin(b) * cosI;
        j2000Longitude = AngleMath.Normalize360((node + Math.Atan2(y, x)) / DegToRad);
        j2000Latitude = Math.Asin(Math.Clamp(z, -1, 1)) / DegToRad;
    }
}
