using System;
using System.Collections.Generic;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Geo;

namespace PolarisDelta.Core.Eclipses;

/// <summary>
/// Trayectoria de un eclipse solar sobre la Tierra: puntos de la línea central (<c>swe_sol_eclipse_where</c>)
/// muestreados durante la fase central a paso fijo y subdivididos donde la sombra corre (cerca de los contactos). Un eclipse solo parcial no tiene línea central: se queda con el
/// lugar del máximo. La construcción asigna (acción puntual); <see cref="TryInterpolate"/> no.
/// </summary>
public sealed class EclipsePath
{
    /// <summary>Paso de muestreo por defecto (días): 1 minuto.</summary>
    public const double DefaultStep = 1.0 / 1440.0;

    /// <summary>Distancia máxima entre dos puntos consecutivos de la línea (km).</summary>
    public const double MaxChordKm = 10.0;

    private const double MinInterval = 0.05 / 86400.0;

    private readonly double[] _times;
    private readonly double[] _latitudes;
    private readonly double[] _longitudes;
    private readonly double[] _diameters;

    private EclipsePath(Eclipse eclipse, double[] times, double[] latitudes, double[] longitudes, double[] diameters)
    {
        Eclipse = eclipse;
        _times = times;
        _latitudes = latitudes;
        _longitudes = longitudes;
        _diameters = diameters;
    }

    public Eclipse Eclipse { get; }

    /// <summary>Puntos de la línea central (0 si el eclipse no es central).</summary>
    public int Count => _times.Length;

    public ReadOnlySpan<double> Times => _times;

    public ReadOnlySpan<double> Latitudes => _latitudes;

    /// <summary>Longitudes geográficas (−180°, 180°], positivas al este.</summary>
    public ReadOnlySpan<double> Longitudes => _longitudes;

    /// <summary>Diámetro de la sombra central en cada punto (km, plano fundamental).</summary>
    public ReadOnlySpan<double> CoreDiametersKm => _diameters;

    /// <summary>Calcula la línea central de <paramref name="eclipse"/> (solar) con paso <paramref name="step"/> días.</summary>
    /// <exception cref="ArgumentException">El eclipse no es solar o el paso no es válido.</exception>
    /// <exception cref="EphemerisException">Error de Swiss Ephemeris.</exception>
    public static EclipsePath Compute(EphemerisService ephemeris, in Eclipse eclipse, double step = DefaultStep)
    {
        ArgumentNullException.ThrowIfNull(ephemeris);
        if (eclipse.Kind != EclipseKind.Solar)
            throw new ArgumentException("Solo los eclipses solares tienen trayectoria sobre la Tierra.", nameof(eclipse));
        if (!(step > 0 && step <= 0.01))
            throw new ArgumentOutOfRangeException(nameof(step), step, "Debe estar en (0, 0,01] días.");

        double begin = eclipse.TotalBeginJd;
        double end = eclipse.TotalEndJd;
        if (!eclipse.IsCentral || double.IsNaN(begin) || double.IsNaN(end) || end <= begin)
            return new EclipsePath(eclipse, [], [], [], []);

        // Paso fijo más los dos extremos de la fase central. En los contactos el eje roza el limbo y Swiss Ephemeris
        // puede no darlo ya como central: el extremo se busca por bisección hacia dentro. Allí la sombra recorre
        // miles de km por minuto, así que los intervalos se subdividen hasta que dos puntos consecutivos disten
        // menos de MaxChordKm (o el intervalo baje de MinInterval).
        var points = new List<Sample>();
        double first = Edge(ephemeris, begin, Math.Min(begin + step, end));
        double last = Edge(ephemeris, end, Math.Max(end - step, begin));
        Sample previous = default;
        bool hasPrevious = false;
        for (double t = first; ; t += step)
        {
            double time = Math.Min(t, last);
            if (TrySample(ephemeris, time, out Sample current))
            {
                if (hasPrevious) Refine(ephemeris, previous, current, points);
                points.Add(current);
                previous = current;
                hasPrevious = true;
            }

            if (time >= last) break;
        }

        int n = points.Count;
        var times = new double[n];
        var lat = new double[n];
        var lon = new double[n];
        var diameter = new double[n];
        for (int k = 0; k < n; k++)
        {
            times[k] = points[k].Jd;
            lat[k] = points[k].Latitude;
            lon[k] = points[k].Longitude;
            diameter[k] = points[k].DiameterKm;
        }

        return new EclipsePath(eclipse, times, lat, lon, diameter);
    }

    /// <summary>Añade a <paramref name="points"/> los puntos intermedios (en orden) entre a y b.</summary>
    private static void Refine(EphemerisService ephemeris, in Sample a, in Sample b, List<Sample> points)
    {
        if (b.Jd - a.Jd < MinInterval ||
            PlaceCatalog.DistanceKm(a.Latitude, a.Longitude, b.Latitude, b.Longitude) < MaxChordKm)
            return;
        double mid = 0.5 * (a.Jd + b.Jd);
        if (!TrySample(ephemeris, mid, out Sample m)) return;
        Refine(ephemeris, a, m, points);
        points.Add(m);
        Refine(ephemeris, m, b, points);
    }

    private static bool TrySample(EphemerisService ephemeris, double jd, out Sample sample)
    {
        bool ok = ephemeris.TrySolarEclipseCenter(jd, out double lat, out double lon, out bool central, out double d)
                  && central;
        sample = new Sample(jd, lat, lon, d);
        return ok;
    }

    private readonly record struct Sample(double Jd, double Latitude, double Longitude, double DiameterKm);

    /// <summary>
    /// Instante más cercano a <paramref name="contact"/>, yendo hacia <paramref name="inside"/>, en que la línea
    /// central existe (bisección hasta ~0,01 s).
    /// </summary>
    private static double Edge(EphemerisService ephemeris, double contact, double inside)
    {
        if (IsCentral(ephemeris, contact)) return contact;
        if (!IsCentral(ephemeris, inside)) return inside;
        double outer = contact;
        double inner = inside;
        for (int k = 0; k < 24; k++)
        {
            double mid = 0.5 * (outer + inner);
            if (IsCentral(ephemeris, mid)) inner = mid;
            else outer = mid;
        }

        return inner;
    }

    private static bool IsCentral(EphemerisService ephemeris, double jd) =>
        ephemeris.TrySolarEclipseCenter(jd, out _, out _, out bool central, out _) && central;

    /// <summary>
    /// Punto de la línea central en <paramref name="jd"/> (interpolación lineal entre muestras, longitud
    /// desenrollada). False fuera de la fase central. Sin asignaciones.
    /// </summary>
    public bool TryInterpolate(double jd, out double latitude, out double longitude)
    {
        latitude = longitude = double.NaN;
        if (_times.Length < 2 || jd < _times[0] || jd > _times[^1]) return false;

        int lo = 0;
        int hi = _times.Length - 1;
        while (hi - lo > 1)
        {
            int mid = (lo + hi) >>> 1;
            if (_times[mid] <= jd) lo = mid;
            else hi = mid;
        }

        double s = (jd - _times[lo]) / (_times[hi] - _times[lo]);
        latitude = _latitudes[lo] + s * (_latitudes[hi] - _latitudes[lo]);
        longitude = AngleMath.Normalize180(_longitudes[lo] + s * AngleMath.Normalize180(_longitudes[hi] - _longitudes[lo]));
        return true;
    }
}
