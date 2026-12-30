using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Text;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Export;
using PolarisDelta.Core.Layout;
using PolarisDelta.Core.Storage;

namespace PolarisDelta.DiffFuzz;

/// <summary>Propiedades sin oráculo externo: entradas límite, ficheros manipulados, ida y vuelta de textos y geometría.</summary>
internal static class Robustness
{
    private static readonly double[] Extremes =
    [
        double.NaN, double.PositiveInfinity, double.NegativeInfinity, double.MaxValue, double.MinValue, 0, -1e9, 1e9, 625000.5,
        2159345.5, 2159716.5, 2597641.5, 2597642, 2378496.5, Math.BitDecrement(2378496.5), Math.BitIncrement(2378496.5), 1e300,
    ];

    public static void Run(string ephe, Random rnd, int n, Report report)
    {
        Limits(ephe, rnd, n / 20, report);
        Formats(rnd, n * 5, report);
        Spreads(rnd, n, report);
        Settings(rnd, n, report);
        Csv(rnd, n, report);
        Charts(rnd, n / 10, report);
    }

    /// <summary>Fechas imposibles: o un resultado finito o un error declarado; y el servicio debe seguir calculando bien después.</summary>
    private static void Limits(string ephe, Random rnd, int n, Report report)
    {
        using var service = new EphemerisService(ephe);
        CelestialBody[] bodies = Enum.GetValues<CelestialBody>();
        Ayanamsa[] ayanamsas = Enum.GetValues<Ayanamsa>();
        double reference = service.Calculate(2460000.5, CelestialBody.Moon, new CalculationOptions(ZodiacSettings.Tropical)).Longitude;
        for (int i = 0; i < n; i++)
        {
            report.Count("límites");
            double jd = Extremes[rnd.Next(Extremes.Length)];
            CelestialBody body = bodies[rnd.Next(bodies.Length)];
            ZodiacSettings z = rnd.Next(2) == 0 ? ZodiacSettings.Tropical : ZodiacSettings.Sidereal(ayanamsas[rnd.Next(ayanamsas.Length)]);
            string context = FormattableString.Invariant($"[{jd:R} {body} {(z.IsSidereal ? z.Ayanamsa.ToString() : "tropical")}]");
            try
            {
                if (service.TryCalculate(jd, body, new CalculationOptions(z), out BodyPosition p, out _) &&
                    !(double.IsFinite(p.Longitude) && p.Longitude is >= 0 and < 360 && Math.Abs(p.Latitude) <= 90))
                    report.Fail("límites", $"posición no válida sin error ({p.Longitude})  {context}");
            }
            catch (Exception ex)
            {
                report.Fail("límites", $"posición: {ex.GetType().Name}  {context}");
            }

            try
            {
                HouseCusps h = service.CalculateHouses(jd, new GeoLocation(40, -3), HouseSystem.Placidus, z);
                if (!double.IsFinite(h.Ascendant)) report.Fail("límites", $"Ascendente no finito sin error  {context}");
            }
            catch (EphemerisException)
            {
            }
            catch (Exception ex)
            {
                report.Fail("límites", $"casas: {ex.GetType().Name}  {context}");
            }

            double again = service.Calculate(2460000.5, CelestialBody.Moon, new CalculationOptions(ZodiacSettings.Tropical)).Longitude;
            if (Math.Abs(again - reference) > 1e-9) report.Fail("límites", $"la Luna de después cambia  {context}");
        }
    }

    private static void Formats(Random rnd, int n, Report report)
    {
        Span<char> buffer = stackalloc char[24];
        for (int i = 0; i < n; i++)
        {
            report.Count("formato ° ' \"");
            double lon = rnd.Next(3) == 0 ? rnd.Next(0, 1296000) / 3600.0 + (rnd.NextDouble() - 0.5) * 1e-9 : rnd.NextDouble() * 720 - 360;
            Dms d = Dms.FromLongitude(lon);
            // Reconstruido desde los campos: a menos de medio segundo de arco del valor original, en decimal.
            decimal back = (int)d.Sign * 30m + d.Degrees + d.Minutes / 60m + d.Seconds / 3600m;
            decimal diff = Math.Abs((back - (decimal)lon) % 360m);
            diff = Math.Min(diff, 360m - diff) * 3600m;
            if (diff > 0.500001m || d.Degrees is < 0 or > 29 || d.Minutes is < 0 or > 59 || d.Seconds is < 0 or > 59)
                report.Fail("formato ° ' \"", FormattableString.Invariant($"{lon:R} da {d.Sign} {d.Degrees} {d.Minutes} {d.Seconds}"));
            double signed = rnd.NextDouble() * 400 - 200;
            string text = new(buffer[..Dms.FormatSigned(signed, buffer)]);
            string[] parts = text[1..].Split('°', '\'', '"');
            double value = (int.Parse(parts[0]) + int.Parse(parts[1]) / 60.0 + int.Parse(parts[2]) / 3600.0) * (text[0] == '-' ? -1 : 1);
            if (Math.Abs(value - signed) * 3600 > 0.500001) report.Fail("formato ° ' \"", FormattableString.Invariant($"{signed:R} da {text}"));
        }
    }

    private static void Spreads(Random rnd, int n, Report report)
    {
        for (int i = 0; i < n; i++)
        {
            report.Count("anti-solapamiento");
            int count = rnd.Next(1, 17);
            double gap = rnd.NextDouble() * 12;
            double center = rnd.NextDouble() * 360, width = rnd.Next(2) == 0 ? 360 : rnd.NextDouble() * 20;
            double[] angles = Enumerable.Range(0, count).Select(_ => AngleMath.Normalize360(center + rnd.NextDouble() * width)).ToArray();
            var result = new double[count];
            AngularSpread.Spread(angles, gap, result, new int[count]);
            double[] sorted = result.Order().ToArray();
            double min = count == 1 ? 360 : Enumerable.Range(0, count).Min(k => k + 1 < count ? sorted[k + 1] - sorted[k] : sorted[0] + 360 - sorted[k]);
            report.Measure("anti-solapamiento", new Metric("hueco que falta", 0.5, false, 1, "°"), Math.Max(0, Math.Min(gap, 360.0 / count) - min),
                FormattableString.Invariant($"{count} glifos, hueco {gap:F2}°, ancho {width:F1}°"));
            // El orden circular se conserva.
            int[] before = Enumerable.Range(0, count).OrderBy(k => angles[k]).ToArray(), after = Enumerable.Range(0, count).OrderBy(k => result[k]).ToArray();
            int shift = Array.IndexOf(after, before[0]);
            if (!before.Select((v, k) => after[(k + shift) % count] == v).All(x => x)) report.Fail("anti-solapamiento", "cambia el orden de los glifos");
        }
    }

    private static string Text(Random rnd, int max)
    {
        const string pool = "abcñÁ9 ,;\"'\\=[]\r\n\t\0#%_-ß漢😀\u2028\u0085\u200f\ufeff<>&--";
        var s = new StringBuilder();
        for (int k = rnd.Next(max); k > 0; k--)
        {
            Rune r = pool.EnumerateRunes().ElementAt(rnd.Next(pool.EnumerateRunes().Count()));
            s.Append(r.ToString());
        }

        return s.ToString();
    }

    private static void Settings(Random rnd, int n, Report report)
    {
        for (int i = 0; i < n; i++)
        {
            report.Count("ajustes");
            string text = Text(rnd, 24);
            long number = rnd.NextInt64(long.MinValue, long.MaxValue);
            try
            {
                var file = new SettingsFile();
                bool accepted = true;
                try
                {
                    file.Set("clave", text);
                }
                catch (ArgumentException)
                {
                    accepted = false;
                }

                file.Set("n", number);
                var writer = new StringWriter();
                file.WriteTo(writer);
                SettingsFile back = SettingsFile.Parse(new StringReader(writer.ToString()));
                if (accepted && back.GetText("clave", "?") != text) report.Fail("ajustes", "un texto aceptado no vuelve igual");
                if (back.GetInteger("n", 0) != number) report.Fail("ajustes", "un número no vuelve igual");
                // Fichero manipulado: cortado, con basura intercalada. Nunca una excepción.
                string damaged = writer.ToString();
                for (int k = 0; k < 3; k++) damaged = damaged.Insert(rnd.Next(damaged.Length + 1), Text(rnd, 8));
                SettingsFile.Parse(new StringReader(damaged[..rnd.Next(damaged.Length + 1)]));
            }
            catch (Exception ex)
            {
                report.Fail("ajustes", ex.GetType().Name + "  [" + text + "]");
            }
        }
    }

    private static void Csv(Random rnd, int n, Report report)
    {
        for (int i = 0; i < n; i++)
        {
            report.Count("CSV");
            int columns = rnd.Next(1, 5);
            string[][] rows = Enumerable.Range(0, rnd.Next(1, 5)).Select(_ => Enumerable.Range(0, columns).Select(_ => Text(rnd, 10)).ToArray()).ToArray();
            var table = new CsvTable(rows[0]);
            foreach (string[] row in rows.Skip(1)) table.AddRow(row);
            List<string[]> back = Rfc4180(table.ToString());
            if (back.Count != rows.Length || !back.Zip(rows).All(p => p.First.SequenceEqual(p.Second))) report.Fail("CSV", "la tabla no vuelve igual");
            double value = BitConverter.Int64BitsToDouble(rnd.NextInt64());
            if (double.IsFinite(value) && double.Parse(CsvTable.Number(value), CultureInfo.InvariantCulture) != value) report.Fail("CSV", "un número no vuelve igual");
        }
    }

    /// <summary>Lector RFC 4180 mínimo, escrito aparte del código que se prueba.</summary>
    private static List<string[]> Rfc4180(string text)
    {
        var rows = new List<string[]>();
        var row = new List<string>();
        int i = 0;
        while (i < text.Length)
        {
            var field = new StringBuilder();
            if (text[i] == '"')
            {
                for (i++; text[i] != '"' || (i + 1 < text.Length && text[i + 1] == '"'); i++)
                {
                    if (text[i] == '"') i++;
                    field.Append(text[i]);
                }

                i++;
            }
            else
            {
                while (text[i] is not (',' or '\r')) field.Append(text[i++]);
            }

            row.Add(field.ToString());
            if (text[i] == ',')
            {
                i++;
                if (text[i] == '\r')
                {
                    row.Add("");
                }
                else
                {
                    continue;
                }
            }

            i += 2;
            rows.Add(row.ToArray());
            row.Clear();
        }

        return rows;
    }

    private static void Charts(Random rnd, int n, Report report)
    {
        string path = Path.Combine(Path.GetTempPath(), "difffuzz-" + Guid.NewGuid().ToString("N"), "CNatales.db");
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        try
        {
            using var store = new NatalChartStore(path);
            var expected = new Dictionary<long, SavedChart>();
            for (int i = 0; i < n; i++)
            {
                report.Count("cartas guardadas");
                if (rnd.Next(5) == 0 && expected.Count > 0)
                {
                    long id = expected.Keys.ElementAt(rnd.Next(expected.Count));
                    store.Delete(id);
                    expected.Remove(id);
                    continue;
                }

                var chart = new SavedChart(0, "x" + Text(rnd, 30), new DateTime(1201, 1, 1).AddSeconds(rnd.NextInt64(0, 1198L * 365 * 86400)), "LMT",
                    Text(rnd, 20), "ES", rnd.NextDouble() * 180 - 90, rnd.NextDouble() * 360 - 180, rnd.Next(-400, 8000), rnd.Next(), AmbiguousTimePolicy.PreferDaylightTime);
                SavedChart saved = store.Save(chart);
                expected[saved.Id] = saved;
            }

            List<SavedChart> all = store.LoadAll();
            if (all.Count != expected.Count) report.Fail("cartas guardadas", $"{all.Count} cartas en vez de {expected.Count}");
            foreach (SavedChart c in all)
            {
                SavedChart e = expected[c.Id];
                if (c.Name != e.Name || c.PlaceName != e.PlaceName || c.BirthLocal != e.BirthLocal || c.Latitude != e.Latitude ||
                    c.Longitude != e.Longitude || c.AltitudeMeters != e.AltitudeMeters || c.Ambiguity != e.Ambiguity || c.GeonameId != e.GeonameId)
                    report.Fail("cartas guardadas", $"una carta no vuelve igual: {e.BirthLocal:o} {c.BirthLocal:o}");
            }
        }
        catch (Exception ex)
        {
            report.Fail("cartas guardadas", ex.GetType().Name + ": " + ex.Message);
        }
        finally
        {
            Directory.Delete(Path.GetDirectoryName(path)!, true);
        }
    }
}
