using System;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.AstroMap;

/// <summary>
/// Espacio Local: dirección (acimut) de cada cuerpo en el horizonte de un lugar y el círculo máximo que sale del lugar
/// en esa dirección. Geocéntrico y sin refracción, como <c>swe_azalt</c> con la altura verdadera. Sin asignaciones.
/// </summary>
public static class LocalSpace
{
    /// <summary>Paso en distancia angular del muestreo de un círculo máximo (grados).</summary>
    public const double GreatCircleStep = 2.0;

    /// <summary>Puntos de un círculo máximo completo (0° a 360°, ambos incluidos).</summary>
    public const int GreatCirclePoints = 181;

    private const double DegToRad = Math.PI / 180.0;

    /// <summary>
    /// Acimut (grados desde el norte hacia el este, 0–360) y altura verdadera de un cuerpo de ascensión recta
    /// <paramref name="rightAscension"/> y declinación <paramref name="declination"/> visto desde
    /// (<paramref name="latitude"/>, <paramref name="longitude"/>) con tiempo sidéreo de Greenwich
    /// <paramref name="siderealTime"/>.
    /// </summary>
    public static double Azimuth(double rightAscension, double declination, double siderealTime, double latitude,
        double longitude, out double altitude)
    {
        double h = (siderealTime + longitude - rightAscension) * DegToRad;
        double phi = latitude * DegToRad;
        double dec = declination * DegToRad;
        double sinAlt = Math.Sin(phi) * Math.Sin(dec) + Math.Cos(phi) * Math.Cos(dec) * Math.Cos(h);
        altitude = Math.Asin(Math.Clamp(sinAlt, -1, 1)) / DegToRad;
        // Desde el norte hacia el este: tan A = −sen H / (tan δ cos φ − sen φ cos H).
        double y = -Math.Sin(h) * Math.Cos(dec);
        double x = Math.Sin(dec) * Math.Cos(phi) - Math.Cos(dec) * Math.Sin(phi) * Math.Cos(h);
        return AngleMath.Normalize360(Math.Atan2(y, x) / DegToRad);
    }

    /// <summary>
    /// Punto a distancia angular <paramref name="distance"/> (grados) de (<paramref name="latitude"/>,
    /// <paramref name="longitude"/>) siguiendo el rumbo inicial <paramref name="azimuth"/> por un círculo máximo.
    /// </summary>
    public static void Destination(double latitude, double longitude, double azimuth, double distance,
        out double destinationLatitude, out double destinationLongitude)
    {
        double phi = latitude * DegToRad;
        double a = azimuth * DegToRad;
        double d = distance * DegToRad;
        double sinPhi2 = Math.Sin(phi) * Math.Cos(d) + Math.Cos(phi) * Math.Sin(d) * Math.Cos(a);
        double phi2 = Math.Asin(Math.Clamp(sinPhi2, -1, 1));
        double dLon = Math.Atan2(Math.Sin(a) * Math.Sin(d) * Math.Cos(phi), Math.Cos(d) - Math.Sin(phi) * sinPhi2);
        destinationLatitude = phi2 / DegToRad;
        destinationLongitude = AngleMath.Normalize180(longitude + dLon / DegToRad);
    }

    /// <summary>
    /// Círculo máximo completo que sale del lugar con rumbo <paramref name="azimuth"/>: <see cref="GreatCirclePoints"/>
    /// puntos de 0° a 360° de distancia (el antípoda está a 180°).
    /// </summary>
    /// <returns>Puntos escritos.</returns>
    public static int GreatCircle(double latitude, double longitude, double azimuth, Span<double> latitudes,
        Span<double> longitudes)
    {
        int n = Math.Min(GreatCirclePoints, Math.Min(latitudes.Length, longitudes.Length));
        for (int k = 0; k < n; k++)
            Destination(latitude, longitude, azimuth, k * GreatCircleStep, out latitudes[k], out longitudes[k]);
        return n;
    }
}
