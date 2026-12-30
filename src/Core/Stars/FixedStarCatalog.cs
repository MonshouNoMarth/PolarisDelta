using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;

namespace PolarisDelta.Core.Stars;

/// <summary>
/// Objetos del catálogo de estrellas fijas de Swiss Ephemeris (<c>sefstars.txt</c>): una entrada por designación, con
/// su primer nombre tradicional, los demás nombres y la magnitud. Solo lee el fichero de datos; las posiciones las
/// calcula <see cref="FixedStarSky"/> con Swiss Ephemeris. Se carga una vez (acción del usuario).
/// </summary>
public sealed class FixedStarCatalog
{
    private readonly FixedStarEntry[] _entries;
    private readonly Dictionary<string, int> _byNomenclature;

    private FixedStarCatalog(FixedStarEntry[] entries, int recordCount)
    {
        _entries = entries;
        RecordCount = recordCount;
        _byNomenclature = new Dictionary<string, int>(entries.Length, StringComparer.Ordinal);
        for (int i = 0; i < entries.Length; i++)
            _byNomenclature[entries[i].Nomenclature] = i;

        ByName = new int[entries.Length];
        ByMagnitude = new int[entries.Length];
        for (int i = 0; i < entries.Length; i++)
        {
            ByName[i] = i;
            ByMagnitude[i] = i;
        }

        Array.Sort(ByName, (a, b) =>
        {
            int c = string.Compare(SortName(entries[a]), SortName(entries[b]), StringComparison.OrdinalIgnoreCase);
            return c != 0 ? c : a.CompareTo(b);
        });
        Array.Sort(ByMagnitude, (a, b) =>
        {
            double ma = entries[a].Magnitude;
            double mb = entries[b].Magnitude;
            if (double.IsNaN(ma) || double.IsNaN(mb))
                return double.IsNaN(ma) == double.IsNaN(mb) ? a.CompareTo(b) : double.IsNaN(ma) ? 1 : -1;
            int c = ma.CompareTo(mb);
            return c != 0 ? c : a.CompareTo(b);
        });
    }

    public ReadOnlySpan<FixedStarEntry> Entries => _entries;

    public int Count => _entries.Length;

    public FixedStarEntry this[int index] => _entries[index];

    /// <summary>Registros válidos del fichero (con nombres repetidos): Swiss Ephemeris los numera desde 1.</summary>
    public int RecordCount { get; }

    /// <summary>Índices ordenados por nombre (o designación si no tiene), sin distinguir mayúsculas.</summary>
    public int[] ByName { get; }

    /// <summary>Índices de la más brillante a la más débil; los objetos sin magnitud al final.</summary>
    public int[] ByMagnitude { get; }

    /// <summary>Índice de la entrada con esa designación, o −1.</summary>
    public int IndexOf(string nomenclature) =>
        _byNomenclature.TryGetValue(nomenclature, out int i) ? i : -1;

    /// <summary>Índice de la entrada de un nombre devuelto por Swiss Ephemeris (<c>Aldebaran,alTau</c>), o −1.</summary>
    public int IndexOfSwissName(string swissName)
    {
        int comma = swissName.IndexOf(',');
        return comma < 0 ? -1 : IndexOf(swissName[(comma + 1)..].Trim());
    }

    /// <exception cref="IOException">No se pudo leer el fichero.</exception>
    /// <exception cref="FormatException">Un registro no tiene el formato de <c>sefstars.txt</c>.</exception>
    public static FixedStarCatalog Load(string path)
    {
        using var reader = new StreamReader(path, System.Text.Encoding.Latin1);
        return Load(reader);
    }

    /// <inheritdoc cref="Load(string)"/>
    public static FixedStarCatalog Load(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        var entries = new List<FixedStarEntry>(1200);
        var names = new List<List<string>>(1200);
        var index = new Dictionary<string, int>(StringComparer.Ordinal);
        int records = 0;
        int lineNumber = 0;
        string? line;
        while ((line = reader.ReadLine()) is not null)
        {
            lineNumber++;
            if (line.Length == 0 || line[0] == '#' || string.IsNullOrWhiteSpace(line)) continue;
            string[] fields = line.Split(',');
            if (fields.Length < 14)
                throw new FormatException($"sefstars.txt, línea {lineNumber}: se esperaban al menos 14 campos.");

            string name = fields[0].Trim();
            string nomenclature = fields[1].Trim();
            if (nomenclature.Length == 0)
                throw new FormatException($"sefstars.txt, línea {lineNumber}: registro sin designación.");
            double magnitude = Number(fields[13], lineNumber, "magnitud");
            // Sin magnitud: 999.99 (galaxias, cúmulos, centro galáctico) o puntos de referencia sin movimiento propio ni
            // paralaje y magnitud 0 (polo galáctico, 0° de J2000, polo del Sol…).
            bool referencePoint = magnitude == 0 && Number(fields[9], lineNumber, "movimiento propio") == 0 &&
                                  Number(fields[10], lineNumber, "movimiento propio") == 0 &&
                                  Number(fields[12], lineNumber, "paralaje") == 0;
            if (magnitude >= 999 || referencePoint) magnitude = double.NaN;

            records++;
            if (index.TryGetValue(nomenclature, out int existing))
            {
                if (name.Length > 0 && !names[existing].Contains(name)) names[existing].Add(name);
                continue;
            }

            index[nomenclature] = entries.Count;
            names.Add(name.Length > 0 ? [name] : []);
            entries.Add(new FixedStarEntry(string.Empty, nomenclature, string.Empty, magnitude,
                RoyalStars.IndexOfNomenclature(nomenclature)));
        }

        var result = new FixedStarEntry[entries.Count];
        for (int i = 0; i < result.Length; i++)
        {
            FixedStarEntry e = entries[i];
            List<string> n = names[i];
            result[i] = new FixedStarEntry(n.Count > 0 ? n[0] : string.Empty, e.Nomenclature,
                n.Count > 1 ? string.Join(", ", n.GetRange(1, n.Count - 1)) : string.Empty, e.Magnitude, e.RoyalIndex);
        }

        return new FixedStarCatalog(result, records);
    }

    private static double Number(string field, int lineNumber, string what)
    {
        if (double.TryParse(field.Trim(), NumberStyles.Float, CultureInfo.InvariantCulture, out double value)) return value;
        throw new FormatException($"sefstars.txt, línea {lineNumber}: {what} no válido «{field.Trim()}».");
    }

    private static string SortName(in FixedStarEntry e) => e.Name.Length > 0 ? e.Name : e.Nomenclature;
}
