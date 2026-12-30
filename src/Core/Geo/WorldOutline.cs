using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;

namespace PolarisDelta.Core.Geo;

/// <summary>
/// Costas y fronteras terrestres del mundo (Natural Earth 1:50m, dominio público) como polilíneas de longitud y
/// latitud geográficas en grados. Fichero <c>data/geo/world.tsv.gz</c>, generado con
/// <c>tools/build_world_outline.py</c>.
/// </summary>
public sealed class WorldOutline
{
    private readonly double[] _longitudes;
    private readonly double[] _latitudes;
    private readonly int[] _starts;
    private readonly OutlineKind[] _kinds;

    private WorldOutline(double[] longitudes, double[] latitudes, int[] starts, OutlineKind[] kinds)
    {
        _longitudes = longitudes;
        _latitudes = latitudes;
        _starts = starts;
        _kinds = kinds;
    }

    /// <summary>Número de polilíneas.</summary>
    public int LineCount => _kinds.Length;

    /// <summary>Número total de puntos.</summary>
    public int PointCount => _longitudes.Length;

    public OutlineKind KindOf(int line) => _kinds[line];

    /// <summary>Longitudes (grados, este positivo) de los puntos de la polilínea.</summary>
    public ReadOnlySpan<double> Longitudes(int line) => _longitudes.AsSpan(_starts[line], Count(line));

    /// <summary>Latitudes (grados, norte positivo) de los puntos de la polilínea.</summary>
    public ReadOnlySpan<double> Latitudes(int line) => _latitudes.AsSpan(_starts[line], Count(line));

    public int Count(int line) => _starts[line + 1] - _starts[line];

    /// <summary>Carga el fichero comprimido con gzip.</summary>
    public static WorldOutline Load(Stream gzip)
    {
        using var unzip = new GZipStream(gzip, CompressionMode.Decompress);
        using var reader = new StreamReader(unzip);
        return Parse(reader);
    }

    /// <summary>Lee el formato de texto: <c>C|B TAB lon,lat lon,lat …</c> por línea.</summary>
    /// <exception cref="FormatException">Línea mal formada.</exception>
    public static WorldOutline Parse(TextReader reader)
    {
        var lon = new List<double>(90_000);
        var lat = new List<double>(90_000);
        var starts = new List<int>(2_000) { 0 };
        var kinds = new List<OutlineKind>(2_000);
        int number = 0;
        while (reader.ReadLine() is string line)
        {
            number++;
            if (line.Length == 0) continue;
            if (line.Length < 3 || line[1] != '\t' || (line[0] != 'C' && line[0] != 'B'))
                throw new FormatException($"world.tsv: línea {number} mal formada.");

            ReadOnlySpan<char> rest = line.AsSpan(2);
            int points = 0;
            while (rest.Length > 0)
            {
                int space = rest.IndexOf(' ');
                ReadOnlySpan<char> pair = space < 0 ? rest : rest[..space];
                rest = space < 0 ? ReadOnlySpan<char>.Empty : rest[(space + 1)..];
                int comma = pair.IndexOf(',');
                if (comma < 0 ||
                    !double.TryParse(pair[..comma], NumberStyles.Float, CultureInfo.InvariantCulture, out double x) ||
                    !double.TryParse(pair[(comma + 1)..], NumberStyles.Float, CultureInfo.InvariantCulture, out double y) ||
                    x < -180 || x > 180 || y < -90 || y > 90)
                    throw new FormatException($"world.tsv: coordenada no válida en la línea {number}.");
                lon.Add(x);
                lat.Add(y);
                points++;
            }

            if (points < 2) throw new FormatException($"world.tsv: polilínea de menos de 2 puntos en la línea {number}.");
            starts.Add(lon.Count);
            kinds.Add(line[0] == 'C' ? OutlineKind.Coastline : OutlineKind.Border);
        }

        return new WorldOutline(lon.ToArray(), lat.ToArray(), starts.ToArray(), kinds.ToArray());
    }
}
