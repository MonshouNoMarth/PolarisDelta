using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.DiffFuzz;

/// <summary>Hora civil → UTC de <see cref="CivilTime"/> frente a la implementación de Python (<c>zones.py</c>).</summary>
internal static class Zones
{
    public static void Run(string script, Random rnd, int count, Report report)
    {
        string[] zones = File.ReadAllLines("/usr/share/zoneinfo/tzdata.zi").Where(l => l.StartsWith("Z ", StringComparison.Ordinal))
            .Select(l => l.Split(' ')[1]).Where(z => z.Contains('/')).ToArray();
        var cases = new List<(string Zone, DateTime Local)>();
        while (cases.Count < count)
        {
            string zone = zones[rnd.Next(zones.Length)];
            DateTime local = new DateTime(1850, 1, 1).AddMinutes(rnd.NextInt64(0, 190L * 365 * 1440));
            cases.Add((zone, local));
            // Alrededor de cada cambio de hora es donde se falla: se busca uno cercano y se prueban sus minutos.
            CivilZone z = CivilZone.Find(zone);
            DateTime utc = DateTime.SpecifyKind(local, DateTimeKind.Utc);
            TimeSpan offset = z.OffsetAt(utc);
            for (int day = 1; day < 250; day++)
            {
                if (z.OffsetAt(utc.AddDays(day)) == offset) continue;
                DateTime lo = utc.AddDays(day - 1), hi = utc.AddDays(day);
                while ((hi - lo).TotalSeconds > 1)
                {
                    DateTime mid = lo + (hi - lo) / 2;
                    if (z.OffsetAt(mid) == offset) lo = mid; else hi = mid;
                }

                DateTime wall = DateTime.SpecifyKind(hi, DateTimeKind.Unspecified) + offset;
                wall = wall.AddTicks(-(wall.Ticks % TimeSpan.TicksPerMinute));
                for (int k = 0; k < 4; k++) cases.Add((zone, wall.AddMinutes(rnd.Next(-150, 150))));
                break;
            }
        }

        string input = Path.GetTempFileName();
        File.WriteAllLines(input, cases.Select(c => $"{c.Zone}|{c.Local:yyyy-MM-ddTHH:mm:ss}"));
        var info = new ProcessStartInfo("/bin/sh") { RedirectStandardOutput = true };
        foreach (string a in new[] { "-c", "exec python3 \"$0\" < \"$1\"", script, input }) info.ArgumentList.Add(a);
        using Process p = Process.Start(info)!;
        using StreamWriter? export = Environment.GetEnvironmentVariable("DIFFFUZZ_EXPORT_ZONES") is { Length: > 0 } path
            ? new StreamWriter(path) { NewLine = "\n" } : null;
        export?.WriteLine("# Horas civiles aleatorias y sus desfases UTC según Python (zoneinfo). Generado con tools/DiffFuzz/export.sh.");
        foreach ((string zone, DateTime local) in cases)
        {
            string expected = p.StandardOutput.ReadLine() ?? throw new InvalidOperationException("zones.py terminó antes de tiempo.");
            report.Count("zonas horarias");
            export?.WriteLine($"{zone}|{local:yyyy-MM-ddTHH:mm:ss}|{expected}");
            string context = $"{(local.Year < 1900 ? "antes de 1900" : local.Year < 1970 ? "1900–1969" : "desde 1970")} [{zone} {local:yyyy-MM-ddTHH:mm:ss}; Python: {expected}]";
            string standard = Offset(local, zone, AmbiguousTimePolicy.PreferStandardTime);
            string daylight = Offset(local, zone, AmbiguousTimePolicy.PreferDaylightTime);
            string[] e = expected.Split(' ');
            string app = standard == daylight ? standard : standard + " " + daylight;
            if (expected == "gap" || app == "gap")
            {
                if (expected != app) report.Fail("zonas horarias", $"hora {(expected == "gap" ? "inexistente aceptada" : "válida rechazada")} ({app})  {context}");
                continue;
            }

            report.Measure("zonas horarias", new Metric("desfase (estándar)", 0, false, 1, " s"), Math.Abs(double.Parse(standard) - double.Parse(e[0])), context);
            report.Measure("zonas horarias", new Metric("desfase (verano)", 0, false, 1, " s"), Math.Abs(double.Parse(daylight) - double.Parse(e[^1])), context);
        }

        p.WaitForExit();
        File.Delete(input);
    }

    private static string Offset(DateTime local, string zone, AmbiguousTimePolicy policy)
    {
        try
        {
            DateTime utc = CivilTime.ToUtc(local, zone, policy);
            return (DateTime.SpecifyKind(local, DateTimeKind.Unspecified) - DateTime.SpecifyKind(utc, DateTimeKind.Unspecified)).TotalSeconds.ToString("R");
        }
        catch (ArgumentException)
        {
            return "gap";
        }
    }
}
