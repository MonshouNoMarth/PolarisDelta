using System;
using System.Collections.Generic;
using System.Globalization;
using System.Threading;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;

namespace PolarisDelta.Core.Stars;

/// <summary>
/// Posiciones aparentes de todos los objetos de un <see cref="FixedStarCatalog"/> en un instante y un zodiaco
/// (<c>swe_fixstar2_ut</c>, vía <see cref="EphemerisService"/>). Inmutable una vez creado; se calcula fuera del bucle por
/// frame (hilo de fondo de <see cref="FixedStarSkyWorker"/>) y la presentación solo lee sus arrays.
/// </summary>
public sealed class FixedStarSky
{
    private readonly double[] _longitudes;
    private readonly double[] _latitudes;
    private readonly double[] _declinations;
    private readonly bool[] _available;

    private FixedStarSky(FixedStarCatalog catalog, double julianDayUt, ZodiacSettings zodiac, double[] longitudes,
        double[] latitudes, double[] declinations, bool[] available, int[] byLongitude, string[] unavailable)
    {
        Catalog = catalog;
        JulianDayUt = julianDayUt;
        Zodiac = zodiac;
        _longitudes = longitudes;
        _latitudes = latitudes;
        _declinations = declinations;
        _available = available;
        ByLongitude = byLongitude;
        Unavailable = unavailable;
    }

    public FixedStarCatalog Catalog { get; }

    public double JulianDayUt { get; }

    public ZodiacSettings Zodiac { get; }

    /// <summary>Longitud eclíptica (0–360°) en el zodiaco de la consulta, por índice del catálogo.</summary>
    public ReadOnlySpan<double> Longitudes => _longitudes;

    /// <summary>Latitud eclíptica (grados).</summary>
    public ReadOnlySpan<double> Latitudes => _latitudes;

    /// <summary>Declinación ecuatorial de la fecha (grados).</summary>
    public ReadOnlySpan<double> Declinations => _declinations;

    /// <summary>False si Swiss Ephemeris no devolvió el objeto (ver <see cref="Unavailable"/>).</summary>
    public ReadOnlySpan<bool> Available => _available;

    /// <summary>Índices disponibles ordenados por longitud (0° Aries → 360°).</summary>
    public int[] ByLongitude { get; }

    /// <summary>Designaciones que no se pudieron calcular, con el mensaje de Swiss Ephemeris.</summary>
    public string[] Unavailable { get; }

    /// <summary>
    /// Calcula todo el catálogo. Recorre los registros por número de orden (<c>"1"</c>, <c>"2"</c>…) en lugar de por
    /// nombre: es ~6 veces más barato en SwissEphNet y evita su búsqueda por designación, que falla en ~110 objetos que
    /// Swiss Ephemeris C sí encuentra (p. ej. <c>,PSRB1257+12</c>). Cada designación se calcula una vez. Asigna.
    /// </summary>
    /// <exception cref="OperationCanceledException">Se canceló la consulta.</exception>
    public static FixedStarSky Compute(EphemerisService ephemeris, FixedStarCatalog catalog, double julianDayUt,
        ZodiacSettings zodiac, CancellationToken cancellation = default)
    {
        ArgumentNullException.ThrowIfNull(ephemeris);
        ArgumentNullException.ThrowIfNull(catalog);
        int count = catalog.Count;
        var longitudes = new double[count];
        var latitudes = new double[count];
        var declinations = new double[count];
        var available = new bool[count];
        var unavailable = new List<string>();

        // Swiss Ephemeris numera sus registros (sin las copias de la cabecera del fichero): se para en el primer número
        // que no existe. RecordCount (registros del fichero, con copias) acota el recorrido.
        for (int number = 1; number <= catalog.RecordCount; number++)
        {
            cancellation.ThrowIfCancellationRequested();
            string key = number.ToString(CultureInfo.InvariantCulture);
            if (!ephemeris.TryCalculateFixedStar(julianDayUt, key, zodiac, out FixedStarPosition p, out _)) break;
            int i = catalog.IndexOfSwissName(p.Name);
            if (i < 0 || available[i]) continue;
            longitudes[i] = AngleMath.Normalize360(p.Longitude);
            latitudes[i] = p.Latitude;
            declinations[i] = p.Declination;
            available[i] = true;
        }

        for (int i = 0; i < count; i++)
        {
            if (available[i]) continue;
            // Último recurso por nombre tradicional (más caro); si falla, se informa: nunca se deja en 0°.
            FixedStarEntry e = catalog[i];
            string query = e.Name.Length > 0 ? e.Name : "," + e.Nomenclature;
            if (ephemeris.TryCalculateFixedStar(julianDayUt, query, zodiac, out FixedStarPosition p, out string? error) &&
                catalog.IndexOfSwissName(p.Name) == i)
            {
                longitudes[i] = AngleMath.Normalize360(p.Longitude);
                latitudes[i] = p.Latitude;
                declinations[i] = p.Declination;
                available[i] = true;
            }
            else
            {
                unavailable.Add(error ?? e.Nomenclature + ": Swiss Ephemeris devolvió otro objeto.");
            }
        }

        int n = 0;
        var byLongitude = new int[count - unavailable.Count];
        for (int i = 0; i < count; i++)
            if (available[i]) byLongitude[n++] = i;
        Array.Sort(byLongitude, (a, b) =>
        {
            int c = longitudes[a].CompareTo(longitudes[b]);
            return c != 0 ? c : a.CompareTo(b);
        });

        return new FixedStarSky(catalog, julianDayUt, zodiac, longitudes, latitudes, declinations, available,
            byLongitude, unavailable.ToArray());
    }
}
