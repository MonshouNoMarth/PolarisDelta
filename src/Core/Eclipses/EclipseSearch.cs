using System;
using System.Collections.Generic;
using System.Threading;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;

namespace PolarisDelta.Core.Eclipses;

/// <summary>
/// Eclipses solares y lunares de un rango de fechas, en orden cronológico, con Swiss Ephemeris
/// (<c>swe_sol_eclipse_when_glob</c>, <c>swe_sol_eclipse_where</c>, <c>swe_lun_eclipse_when</c>,
/// <c>swe_lun_eclipse_how</c>). Los instantes no dependen del zodiaco; las longitudes del Sol y la Luna sí.
/// </summary>
/// <remarks>Asigna memoria (SwissEphNet y el resultado): acción del usuario o hilo de fondo, nunca por frame.</remarks>
public sealed class EclipseSearch
{
    /// <summary>Rango máximo admitido (días): 200 años (~460 eclipses de cada tipo).</summary>
    public const double MaxSpanDays = 200 * 365.25;

    private readonly EphemerisService _ephemeris;
    private readonly double[] _tret = new double[10];
    private readonly double[] _geopos = new double[10];
    private readonly double[] _attr = new double[20];

    public EclipseSearch(EphemerisService ephemeris)
    {
        _ephemeris = ephemeris ?? throw new ArgumentNullException(nameof(ephemeris));
    }

    /// <summary>Eclipses con el máximo en [<paramref name="startJd"/>, <paramref name="endJd"/>].</summary>
    /// <exception cref="ArgumentException">Rango no válido o sin tipos elegidos.</exception>
    /// <exception cref="EphemerisException">Swiss Ephemeris falló (p. ej. fuera del rango de los ficheros).</exception>
    public Eclipse[] Find(double startJd, double endJd, bool solar, bool lunar, ZodiacSettings zodiac,
        CancellationToken cancellation = default)
    {
        if (!solar && !lunar) throw new ArgumentException("Elige eclipses solares, lunares o ambos.");
        if (double.IsNaN(startJd) || double.IsNaN(endJd) || endJd <= startJd)
            throw new ArgumentException("La fecha final debe ser posterior a la inicial.");
        if (endJd - startJd > MaxSpanDays) throw new ArgumentException("El rango máximo es de 200 años.");

        var result = new List<Eclipse>();
        if (solar) Collect(EclipseKind.Solar, startJd, endJd, zodiac, result, cancellation);
        if (lunar) Collect(EclipseKind.Lunar, startJd, endJd, zodiac, result, cancellation);
        result.Sort(static (a, b) => a.MaximumJd.CompareTo(b.MaximumJd));
        return result.ToArray();
    }

    private void Collect(EclipseKind kind, double startJd, double endJd, ZodiacSettings zodiac, List<Eclipse> output,
        CancellationToken cancellation)
    {
        // Se empieza un poco antes para no perder un eclipse cuyo máximo cae justo en startJd.
        double t = startJd - 1;
        while (true)
        {
            cancellation.ThrowIfCancellationRequested();
            Array.Clear(_tret);
            Array.Clear(_attr);
            Array.Clear(_geopos);
            bool central = false;
            EclipseType type = kind == EclipseKind.Solar
                ? _ephemeris.NextSolarEclipse(t, _tret, _geopos, _attr, out central)
                : _ephemeris.NextLunarEclipse(t, _tret, _attr);
            double max = _tret[0];
            if (max > endJd) return;
            // Dos eclipses del mismo tipo distan al menos ~29 días: avanzar 20 días desde el máximo basta.
            t = max + 20;
            if (max < startJd) continue;

            output.Add(Build(kind, type, central, zodiac));
        }
    }

    private Eclipse Build(EclipseKind kind, EclipseType type, bool central, ZodiacSettings zodiac)
    {
        double max = _tret[0];
        var options = CalculationOptions.Geocentric(zodiac);
        BodyPosition sun = _ephemeris.Calculate(max, CelestialBody.Sun, options);
        BodyPosition moon = _ephemeris.Calculate(max, CelestialBody.Moon, options);
        var saros = (int)Math.Round(_attr[9]);
        var member = (int)Math.Round(_attr[10]);
        if (kind == EclipseKind.Solar)
        {
            return new Eclipse(kind, type, central, max, Time(2), Time(3),
                Time(2), Time(3), Time(4), Time(5), _attr[0], double.NaN, _geopos[1], _geopos[0], saros, member,
                sun.Longitude, moon.Longitude, moon.Latitude);
        }

        return new Eclipse(kind, type, false, max, Time(6), Time(7), Time(2), Time(3), Time(4), Time(5),
            _attr[0], _attr[1], double.NaN, double.NaN, saros, member, sun.Longitude, moon.Longitude, moon.Latitude);
    }

    private double Time(int index) => _tret[index] == 0 ? double.NaN : _tret[index];
}
