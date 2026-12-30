using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Threading;

namespace PolarisDelta.Core.Astro;

/// <summary>
/// Zona horaria IANA con su historia completa, al segundo: la tabla de cambios de <c>data/tz/zones.tsv.gz</c>, incrustada en el
/// ensamblado y por tanto igual en todos los sistemas.
/// </summary>
/// <remarks>
/// <see cref="TimeZoneInfo"/> no sirve para fechas históricas: redondea los desfases a minutos (Ámsterdam tuvo +0:19:32 hasta
/// 1937, y 28 s son 7' en el Ascendente), se equivoca en parte de los cambios de hora y en Windows depende del registro del
/// sistema, que no tiene la historia anterior a los años 2000.
/// </remarks>
public sealed class CivilZone
{
    private const string Resource = "zones.tsv.gz";

    private static readonly Lock Gate = new();
    private static readonly Dictionary<string, CivilZone> Cache = new(StringComparer.Ordinal);
    private static Dictionary<string, string>? _lines;
    private static string _version = string.Empty;

    // _offsets[0] vale antes de _instants[0]; _offsets[i + 1], desde _instants[i] (ticks UTC).
    private readonly long[] _instants;
    private readonly long[] _offsets;

    private CivilZone(string id, long[] instants, long[] offsets)
    {
        Id = id;
        _instants = instants;
        _offsets = offsets;
    }

    /// <summary>Identificador IANA.</summary>
    public string Id { get; }

    /// <summary>Versión de la base de datos IANA incluida (p. ej. <c>2026a</c>).</summary>
    public static string DatabaseVersion
    {
        get
        {
            lock (Gate)
            {
                Lines();
                return _version;
            }
        }
    }

    /// <summary>Zona por su identificador IANA (distingue mayúsculas) o por un alias.</summary>
    /// <exception cref="TimeZoneNotFoundException">La zona no existe.</exception>
    public static CivilZone Find(string timeZoneId)
    {
        ArgumentNullException.ThrowIfNull(timeZoneId);
        lock (Gate)
        {
            if (Cache.TryGetValue(timeZoneId, out CivilZone? cached)) return cached;
            if (!Lines().TryGetValue(timeZoneId, out string? line))
                throw new TimeZoneNotFoundException($"La zona horaria «{timeZoneId}» no existe.");
            CivilZone zone = line[0] == '=' ? Find(line[1..]) : Parse(timeZoneId, line);
            Cache[timeZoneId] = zone;
            return zone;
        }
    }

    /// <summary>Desfase respecto a UTC en un instante. Sin asignaciones (bucle por frame).</summary>
    public TimeSpan OffsetAt(DateTime utc) => new(_offsets[CountUntil(utc.Ticks)]);

    /// <summary>
    /// Desfases posibles de una hora de pared: 0 si no existe (salto al adelantar el reloj), 1 lo normal, 2 si se repite.
    /// </summary>
    /// <param name="smaller">Desfase menor: el de horario estándar cuando la hora se repite.</param>
    /// <param name="larger">Desfase mayor: el de horario de verano cuando la hora se repite.</param>
    public int OffsetsAtWall(DateTime wall, out TimeSpan smaller, out TimeSpan larger)
    {
        // Un desfase nunca pasa de 26 h: solo cuentan los periodos que tocan ese margen alrededor de la hora de pared.
        int first = CountUntil(wall.Ticks - 26 * TimeSpan.TicksPerHour);
        int last = CountUntil(wall.Ticks + 26 * TimeSpan.TicksPerHour);
        long min = long.MaxValue;
        long max = long.MinValue;
        for (int i = first; i <= last; i++)
        {
            long utc = wall.Ticks - _offsets[i];
            if (CountUntil(utc) != i) continue;
            min = Math.Min(min, _offsets[i]);
            max = Math.Max(max, _offsets[i]);
        }

        if (min > max)
        {
            smaller = larger = default;
            return 0;
        }

        smaller = new TimeSpan(min);
        larger = new TimeSpan(max);
        return min == max ? 1 : 2;
    }

    /// <summary>Cambios de desfase ocurridos hasta el instante, incluido (índice de su periodo en <c>_offsets</c>).</summary>
    private int CountUntil(long utcTicks)
    {
        int lo = 0;
        int hi = _instants.Length;
        while (lo < hi)
        {
            int middle = (lo + hi) >>> 1;
            if (_instants[middle] <= utcTicks) lo = middle + 1;
            else hi = middle;
        }

        return lo;
    }

    private static CivilZone Parse(string id, string line)
    {
        string[] fields = line.Split('\t');
        var instants = new long[fields.Length - 1];
        var offsets = new long[fields.Length];
        offsets[0] = Seconds(fields[0]) * TimeSpan.TicksPerSecond;
        long instant = 0;
        for (int i = 1; i < fields.Length; i++)
        {
            ReadOnlySpan<char> field = fields[i];
            int colon = field.IndexOf(':');
            instant += Seconds(field[..colon]);
            instants[i - 1] = DateTime.UnixEpoch.Ticks + instant * TimeSpan.TicksPerSecond;
            offsets[i] = Seconds(field[(colon + 1)..]) * TimeSpan.TicksPerSecond;
        }

        return new CivilZone(id, instants, offsets);
    }

    private static long Seconds(ReadOnlySpan<char> text) =>
        long.Parse(text, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture);

    /// <summary>Línea de cada zona, sin interpretar. La primera vez descomprime la tabla (~20 ms). Llamar dentro de <c>Gate</c>.</summary>
    private static Dictionary<string, string> Lines()
    {
        if (_lines is not null) return _lines;
        using Stream resource = typeof(CivilZone).Assembly.GetManifestResourceStream(Resource)
                                ?? throw new InvalidOperationException("Falta el recurso incrustado " + Resource + ".");
        using var reader = new StreamReader(new GZipStream(resource, CompressionMode.Decompress));
        var lines = new Dictionary<string, string>(StringComparer.Ordinal);
        while (reader.ReadLine() is { } line)
        {
            if (line.StartsWith('#'))
            {
                _version = line[1..];
                continue;
            }

            int tab = line.IndexOf('\t');
            lines[line[..tab]] = line[(tab + 1)..];
        }

        return _lines = lines;
    }
}
