using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace PolarisDelta.Core.Mundane;

/// <summary>
/// Biblioteca de cartas fundacionales (<c>data/mundane/foundations.tsv</c>): una línea por acontecimiento con
/// clave, país, fecha del documento, calendario (G/J), GeoNames, lugar, latitud, longitud, acontecimiento y
/// documento, separados por tabuladores. Líneas vacías y las que empiezan por <c>#</c> se ignoran.
/// </summary>
public sealed class FoundationLibrary
{
    private const int ColumnCount = 10;
    private readonly FoundationChart[] _charts;

    private FoundationLibrary(FoundationChart[] charts)
    {
        _charts = charts;
    }

    /// <summary>Todas las cartas, en el orden del fichero (cronológico).</summary>
    public IReadOnlyList<FoundationChart> All => _charts;

    /// <exception cref="FormatException">Línea mal formada (indica el número de línea).</exception>
    public static FoundationLibrary Load(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        var charts = new List<FoundationChart>(64);
        var keys = new HashSet<string>(StringComparer.Ordinal);
        int lineNumber = 0;
        while (reader.ReadLine() is { } line)
        {
            lineNumber++;
            if (line.Length == 0 || line[0] == '#') continue;
            string[] f = line.Split('\t');
            if (f.Length != ColumnCount)
                throw new FormatException($"Cartas fundacionales, línea {lineNumber}: {f.Length} columnas (se esperan {ColumnCount}).");
            try
            {
                var chart = new FoundationChart(f[0], f[1],
                    DateOnly.ParseExact(f[2], "yyyy-MM-dd", CultureInfo.InvariantCulture),
                    f[3] switch
                    {
                        "G" => false,
                        "J" => true,
                        _ => throw new FormatException("calendario «" + f[3] + "» (G o J)"),
                    },
                    int.Parse(f[4], NumberStyles.None, CultureInfo.InvariantCulture), f[5],
                    double.Parse(f[6], NumberStyles.Float, CultureInfo.InvariantCulture),
                    double.Parse(f[7], NumberStyles.Float, CultureInfo.InvariantCulture), f[8], f[9]);
                if (!keys.Add(chart.Key)) throw new FormatException("clave repetida «" + chart.Key + "»");
                charts.Add(chart);
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException or OverflowException)
            {
                throw new FormatException($"Cartas fundacionales, línea {lineNumber}: {ex.Message}", ex);
            }
        }

        return new FoundationLibrary(charts.ToArray());
    }

    /// <summary>Cartas de un país (ISO alfa-2), en orden cronológico.</summary>
    public FoundationChart[] ForCountry(string countryCode)
    {
        var list = new List<FoundationChart>();
        foreach (FoundationChart c in _charts)
            if (string.Equals(c.CountryCode, countryCode, StringComparison.OrdinalIgnoreCase)) list.Add(c);
        list.Sort((a, b) => a.Date.CompareTo(b.Date));
        return list.ToArray();
    }

    /// <summary>Carta por clave, o <c>null</c>.</summary>
    public FoundationChart? Find(string key)
    {
        foreach (FoundationChart c in _charts)
            if (string.Equals(c.Key, key, StringComparison.Ordinal)) return c;
        return null;
    }
}
