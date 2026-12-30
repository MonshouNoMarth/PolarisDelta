using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// Muestra fija de las pruebas diferenciales de <c>tools/DiffFuzz</c>: entradas aleatorias y respuestas de Swiss Ephemeris C
/// (<c>Data/differential.txt</c>) y de Python (<c>Data/zones.txt</c>). Se regeneran con <c>tools/DiffFuzz/export.sh</c>.
/// </summary>
[Collection(EphemerisCollection.Name)]
public sealed class DifferentialReferenceTests
{
    private const double BlockChange = 2378496.5; // 1800-01-01: cambio de fichero de efemérides

    private static readonly Dictionary<string, HouseSystem> Letters = new()
    {
        ["@P"] = HouseSystem.Placidus, ["@K"] = HouseSystem.Koch, ["@W"] = HouseSystem.WholeSign, ["@E"] = HouseSystem.Equal,
        ["@R"] = HouseSystem.Regiomontanus, ["@C"] = HouseSystem.Campanus, ["@O"] = HouseSystem.Porphyry,
        ["@T"] = HouseSystem.Topocentric, ["@B"] = HouseSystem.Alcabitius, ["@M"] = HouseSystem.Morinus,
    };

    private readonly EphemerisService _eph;

    public DifferentialReferenceTests(EphemerisFixture fixture)
    {
        _eph = fixture.Service;
    }

    [Fact]
    public void Positions_match()
    {
        foreach ((string[] q, double[]? e, string line) in Cases("P"))
        {
            Assert.NotNull(e);
            GeoLocation? topo = q[4] == "1" ? new GeoLocation(D(q[5]), D(q[6]), D(q[7])) : null;
            CelestialBody body = q[2] switch
            {
                "10" => CelestialBody.MeanNode, "11" => CelestialBody.TrueNode, "12" => CelestialBody.MeanLilith,
                "13" => CelestialBody.TrueLilith, "146199" => CelestialBody.Eris, _ => (CelestialBody)int.Parse(q[2], CultureInfo.InvariantCulture),
            };
            BodyPosition p = _eph.Calculate(D(q[1]), body, new CalculationOptions(Zodiac(q[3]), topo));
            Arcsec.AngleEqual(e[0], p.Longitude, 1, "Longitud " + line);
            Arcsec.ValueEqual(e[1], p.Latitude, 1, "Latitud " + line);
            Assert.True(Math.Abs(p.DistanceAu - e[2]) < 1e-6, "Distancia " + line);
            // En el cambio de fichero la velocidad topocéntrica de C salta; la de Lilith osculadora es ruidosa en sí misma.
            if (body != CelestialBody.TrueLilith && Math.Abs(D(q[1]) - BlockChange) > 1)
                Arcsec.ValueEqual(e[3], p.LongitudeSpeed, 1, "Velocidad " + line);
            Arcsec.ValueEqual(e[5], p.Declination, 1, "Declinación " + line);
        }
    }

    [Fact]
    public void Houses_match()
    {
        foreach ((string[] q, double[]? e, string line) in Cases("H"))
        {
            var place = new GeoLocation(D(q[3]), D(q[4]));
            if (e is null)
            {
                Assert.Throws<EphemerisException>(() => _eph.CalculateHouses(D(q[1]), place, Letters[q[5]], Zodiac(q[2])));
                continue;
            }

            HouseCusps h = _eph.CalculateHouses(D(q[1]), place, Letters[q[5]], Zodiac(q[2]));
            for (int i = 0; i < 12; i++) Arcsec.AngleEqual(e[i], h[i + 1], 1, $"Cúspide {i + 1} {line}");
            Arcsec.AngleEqual(e[12], h.Ascendant, 1, "ASC " + line);
            Arcsec.AngleEqual(e[13], h.Midheaven, 1, "MC " + line);
            Arcsec.AngleEqual(e[14], h.Armc, 1, "ARMC " + line);
            Arcsec.AngleEqual(e[15], h.Vertex, 1, "Vértice " + line);
        }
    }

    [Fact]
    public void Ayanamsas_match()
    {
        foreach ((string[] q, double[]? e, string line) in Cases("A"))
            Arcsec.AngleEqual(e![0], _eph.GetAyanamsa(D(q[1]), (Ayanamsa)int.Parse(q[2], CultureInfo.InvariantCulture)), 0.05, line);
    }

    [Fact]
    public void Sidereal_time_matches()
    {
        foreach ((string[] q, double[]? e, string line) in Cases("T"))
            Arcsec.AngleEqual(e![0], _eph.SiderealTime(D(q[1])), 0.1, line);
    }

    [Fact]
    public void Fixed_stars_match()
    {
        Dictionary<string, string> stars = FixedStarIndex.Load(_eph);
        foreach ((string[] q, double[]? e, string line) in Cases("F"))
        {
            bool ok = _eph.TryCalculateFixedStar(D(q[1]), stars[q[3][2..]], Zodiac(q[2]), out FixedStarPosition p, out string? error);
            Assert.True(ok, error + " " + line);
            Arcsec.AngleEqual(e![0], p.Longitude, 1, "Longitud " + line);
            Arcsec.ValueEqual(e[1], p.Latitude, 1, "Latitud " + line);
            Arcsec.ValueEqual(e[2], p.Declination, 1, "Declinación " + line);
        }
    }

    [Fact]
    public void Utc_to_julian_day_matches()
    {
        foreach ((string[] q, double[]? e, string line) in Cases("U"))
        {
            DateTime utc = new DateTime(I(q[1]), I(q[2]), I(q[3]), I(q[4]), I(q[5]), 0, DateTimeKind.Utc)
                .AddTicks((long)Math.Round(D(q[6]) * TimeSpan.TicksPerSecond));
            double seconds = Math.Abs(_eph.UtcToJulianDayUt(utc) - e![0]) * 86400;
            Assert.True(seconds < (utc.Year is >= 1972 and < 2028 ? 0.05 : 1), $"{seconds:F3} s {line}");
        }
    }

    [Fact]
    public void Calendars_match()
    {
        foreach ((string[] q, double[]? e, string line) in Cases("J"))
        {
            Assert.True(Math.Abs(JulianDate.ToJulianDay(I(q[1]), I(q[2]), I(q[3]), D(q[4])) - e![0]) < 1e-8, line);
            Assert.True(Math.Abs(JulianDate.ToJulianDayFromJulianCalendar(I(q[1]), I(q[2]), I(q[3]), D(q[4])) - e[1]) < 1e-8, line);
        }

        foreach ((string[] q, double[]? e, string line) in Cases("G"))
        {
            JulianDate.FromJulianDay(D(q[1]), out int year, out int month, out int day, out int hour, out int minute, out int second);
            DateTime expected = new DateTime((int)e![0], (int)e[1], (int)e[2]).AddSeconds(e[3]);
            Assert.True(Math.Abs((new DateTime(year, month, day, hour, minute, second) - expected).TotalSeconds) <= 0.501, line);
        }
    }

    [Fact]
    public void Civil_times_match()
    {
        string[] lines = Read("zones.txt");
        Assert.True(lines.Length > 500);
        foreach (string line in lines)
        {
            string[] f = line.Split('|');
            DateTime wall = DateTime.Parse(f[1], CultureInfo.InvariantCulture);
            string found = CivilZone.Find(f[0]).OffsetsAtWall(wall, out TimeSpan smaller, out TimeSpan larger) switch
            {
                0 => "gap",
                1 => $"{smaller.TotalSeconds}",
                _ => $"{smaller.TotalSeconds} {larger.TotalSeconds}",
            };
            Assert.True(f[2] == found, $"{line}: {found}");
            if (found == "gap") Assert.Throws<ArgumentException>(() => CivilTime.ToUtc(wall, f[0], AmbiguousTimePolicy.PreferStandardTime));
            else Assert.Equal(DateTime.SpecifyKind(wall - smaller, DateTimeKind.Utc), CivilTime.ToUtc(wall, f[0], AmbiguousTimePolicy.PreferStandardTime));
        }
    }

    private static double D(string text) => double.Parse(text, CultureInfo.InvariantCulture);

    private static int I(string text) => int.Parse(text, CultureInfo.InvariantCulture);

    private static ZodiacSettings Zodiac(string mode) =>
        mode == "-1" ? ZodiacSettings.Tropical : ZodiacSettings.Sidereal((Ayanamsa)I(mode));

    private static List<(string[] Query, double[]? Expected, string Line)> Cases(string operation)
    {
        var cases = new List<(string[], double[]?, string)>();
        foreach (string line in Read("differential.txt"))
        {
            string[] halves = line.Split('|');
            string[] query = halves[0].Split(' ');
            if (query[0] == operation)
                cases.Add((query, halves[1] == "err" ? null : halves[1].Split(' ').Select(D).ToArray(), line));
        }

        Assert.True(cases.Count >= 40, $"Solo {cases.Count} casos de «{operation}».");
        return cases;
    }

    private static string[] Read(string file) =>
        File.ReadAllLines(Path.Combine(AppContext.BaseDirectory, "Data", file)).Where(l => l.Length > 0 && l[0] != '#').ToArray();
}
