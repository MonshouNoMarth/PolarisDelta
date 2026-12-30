using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// Línea de referencia: instante, cuerpo, latitud y longitudes geográficas de sus líneas MC, ASC y DSC calculadas
/// con Swiss Ephemeris C (ver <see cref="AstroMapReferenceData"/>).
/// </summary>
internal readonly record struct AstroMapReference(double Jd, CelestialBody Body, double Latitude, double Midheaven,
    double Ascendant, double Descendant);

/// <summary>Acimut (desde el norte hacia el este) y altura verdadera de <c>swe_azalt</c> para un cuerpo y un lugar.</summary>
internal readonly record struct AstroMapAzimuth(double Jd, CelestialBody Body, double Latitude, double Longitude,
    double Azimuth, double Altitude);

/// <summary>Punto de la línea central de <c>swe_sol_eclipse_where</c> en el instante <c>Jd</c> del eclipse con máximo
/// <c>MaximumJd</c>.</summary>
internal readonly record struct AstroMapPathPoint(double MaximumJd, double Jd, double Latitude, double Longitude);
