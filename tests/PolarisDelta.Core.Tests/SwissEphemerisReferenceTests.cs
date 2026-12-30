using System.Collections.Generic;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// Compara el wrapper (SwissEphNet) con swetest (Swiss Ephemeris en C) sobre los mismos ficheros .se1; los casos de
/// 1201–1799 (<see cref="EarlyReferenceData"/>) se generan con pyswisseph, también Swiss Ephemeris C 2.10.03.
/// Tolerancia: 1 segundo de arco en posiciones, cúspides y ángulos; 1"/día en velocidades.
/// </summary>
[Collection(EphemerisCollection.Name)]
public sealed class SwissEphemerisReferenceTests
{
    private const double Tolerance = 1.0;
    private readonly EphemerisService _eph;

    public SwissEphemerisReferenceTests(EphemerisFixture fixture)
    {
        _eph = fixture.Service;
    }

    public static IEnumerable<object[]> Cases()
    {
        foreach (ReferenceCase c in AllCases)
            yield return [c.Name];
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Positions_match_swetest_within_one_arcsecond(string caseName)
    {
        ReferenceCase c = Find(caseName);
        double jd = _eph.JulianDay(c.Year, c.Month, c.Day, c.HourUt);
        foreach (RefPosition r in c.Positions)
        {
            var options = new CalculationOptions(r.Zodiac, r.Topocentric ? c.Location : null);
            BodyPosition p = _eph.Calculate(jd, r.Body, options);
            string what = $"{c.Name} {r.Body} {Describe(r.Zodiac)}{(r.Topocentric ? " topo" : "")}";
            Arcsec.AngleEqual(r.Longitude, p.Longitude, Tolerance, what + " longitud");
            Arcsec.ValueEqual(r.Latitude, p.Latitude, Tolerance, what + " latitud");
            Arcsec.ValueEqual(r.Declination, p.Declination, Tolerance, what + " declinación");
            Arcsec.ValueEqual(r.Speed, p.LongitudeSpeed, Tolerance, what + " velocidad");
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Houses_match_swetest_within_one_arcsecond(string caseName)
    {
        ReferenceCase c = Find(caseName);
        double jd = _eph.JulianDay(c.Year, c.Month, c.Day, c.HourUt);
        foreach (RefHouses r in c.Houses)
        {
            HouseCusps h = _eph.CalculateHouses(jd, c.Location, r.System, r.Zodiac);
            string what = $"{c.Name} {r.System} {Describe(r.Zodiac)}";
            for (int i = 1; i <= 12; i++)
                Arcsec.AngleEqual(r.Cusps[i - 1], h[i], Tolerance, $"{what} cúspide {i}");
            Arcsec.AngleEqual(r.Ascendant, h.Ascendant, Tolerance, what + " ASC");
            Arcsec.AngleEqual(r.Midheaven, h.Midheaven, Tolerance, what + " MC");
            Arcsec.AngleEqual(r.Armc, h.Armc, Tolerance, what + " ARMC");
            Arcsec.AngleEqual(r.Vertex, h.Vertex, Tolerance, what + " Vertex");
        }
    }

    [Theory]
    [MemberData(nameof(Cases))]
    public void Fixed_stars_match_swetest_within_one_arcsecond(string caseName)
    {
        ReferenceCase c = Find(caseName);
        double jd = _eph.JulianDay(c.Year, c.Month, c.Day, c.HourUt);
        foreach (RefStar r in c.Stars)
        {
            Assert.True(_eph.TryCalculateFixedStar(jd, r.Name, ZodiacSettings.Tropical, out FixedStarPosition s,
                out string? error), error);
            Arcsec.AngleEqual(r.Longitude, s.Longitude, Tolerance, $"{c.Name} {r.Name} longitud");
            Arcsec.ValueEqual(r.Latitude, s.Latitude, Tolerance, $"{c.Name} {r.Name} latitud");
            Arcsec.ValueEqual(r.Declination, s.Declination, Tolerance, $"{c.Name} {r.Name} declinación");
        }
    }

    /// <summary>1800–2400 (swetest) y, desde las efemérides 1200–1800, cinco casos de 1201–1799 (pyswisseph).</summary>
    private static IEnumerable<ReferenceCase> AllCases
    {
        get
        {
            foreach (ReferenceCase c in ReferenceData.Cases) yield return c;
            foreach (ReferenceCase c in EarlyReferenceData.Cases) yield return c;
        }
    }

    private static ReferenceCase Find(string name)
    {
        foreach (ReferenceCase c in AllCases)
            if (c.Name == name)
                return c;
        throw new KeyNotFoundException(name);
    }

    private static string Describe(ZodiacSettings z) => z.IsSidereal ? $"sideral {z.Ayanamsa}" : "tropical";
}
