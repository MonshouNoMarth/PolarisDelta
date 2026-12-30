using System;
using System.Collections.Generic;
using System.Linq;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Cycles;
using PolarisDelta.Core.Ephemeris;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// Búsqueda de ciclos frente a Swiss Ephemeris C 2.10.03 (<see cref="CycleReferenceData"/>, generado con
/// tests/tools/generate_cycles_reference.py) y comprobación del refinado con el propio wrapper.
/// </summary>
[Collection(EphemerisCollection.Name)]
public sealed class CycleSearchTests
{
    private readonly EphemerisService _eph;

    public CycleSearchTests(EphemerisFixture fixture)
    {
        _eph = fixture.Service;
    }

    /// <summary>1800–2400 y, desde las efemérides 1200–1800, tres tramos de grandes conjunciones de 1201–1799.</summary>
    private static CycleReferenceCase[] AllCases => [.. CycleReferenceData.Cases, .. EarlyCycleReferenceData.Cases];

    /// <summary>
    /// Una búsqueda que cruza el cambio de fichero de 1800 (sepl_12 → sepl_18) da los eventos de las dos referencias,
    /// generadas cada una en su propio proceso (pyswisseph tampoco tolera alternar ficheros).
    /// </summary>
    [Fact]
    public void A_search_across_1800_matches_both_ephemeris_blocks()
    {
        double start = JulianDate.ToJulianDay(1700, 1, 1, 0);
        double end = JulianDate.ToJulianDay(1850, 1, 1, 0);
        CycleReferenceEvent[] expected =
        [
            .. EarlyCycleReferenceData.Cases.Single(x => x.Name == "JupiterSaturnGreatConjunctions1600to1799").Events
                .Where(e => e.JulianDayUt >= start),
            .. CycleReferenceData.Cases.Single(x => x.Name == "JupiterSaturnGreatConjunctions1801to2000").Events
                .Where(e => e.JulianDayUt < end),
        ];
        CycleSearchResult result = new CycleSearch(_eph).Run(new CycleQuery
        {
            TransitBodies = [CelestialBody.Jupiter, CelestialBody.Saturn],
            IncludeTransitPairs = true,
            Aspects = [AspectType.Conjunction],
            StartJd = start,
            EndJd = end,
            Zodiac = ZodiacSettings.Tropical,
        });

        // 1799-01-01 a 1800-01-01 no tiene gran conjunción: no falta ninguna entre las dos referencias.
        Assert.Equal(expected.Length, result.Events.Length);
        for (int i = 0; i < expected.Length; i++)
        {
            double arcsec = Math.Abs(result.Events[i].JulianDayUt - expected[i].JulianDayUt) *
                            Math.Abs(result.Events[i].RelativeSpeed) * 3600;
            Assert.True(arcsec < 1.0, $"#{i}: {arcsec:F3}\"");
        }
    }

    public static TheoryData<string> CaseNames()
    {
        var data = new TheoryData<string>();
        foreach (CycleReferenceCase c in AllCases) data.Add(c.Name);
        return data;
    }

    [Theory]
    [MemberData(nameof(CaseNames))]
    public void Finds_the_same_instants_as_swiss_ephemeris_c(string name)
    {
        CycleReferenceCase c = AllCases.Single(x => x.Name == name);
        CycleSearchResult result = new CycleSearch(_eph).Run(QueryFor(c));

        Assert.Equal(c.Events.Length, result.Events.Length);
        for (int i = 0; i < c.Events.Length; i++)
        {
            CycleReferenceEvent expected = c.Events[i];
            CycleEvent actual = result.Events[i];
            Assert.Equal(expected.Angle, actual.PhaseAngle);
            // Diferencia de tiempo traducida a arco: |Δt| · |velocidad de la fase|. SwissEphNet (2.08) y el C
            // (2.10.03) difieren hasta ~0,5" en posición (SwissEphemerisReferenceTests).
            double arcsec = Math.Abs(actual.JulianDayUt - expected.JulianDayUt) * Math.Abs(actual.RelativeSpeed) * 3600;
            Assert.True(arcsec < 1.0, $"{c.Name} #{i}: {arcsec:F3}\" (Δt {(actual.JulianDayUt - expected.JulianDayUt) * 86400:F1} s)");
            Assert.True(actual.ResidualArcsec < 0.001, $"{c.Name} #{i}: residuo {actual.ResidualArcsec}\"");
        }
    }

    [Fact]
    public void Refined_events_satisfy_the_aspect_with_the_wrapper_itself()
    {
        var query = new CycleQuery
        {
            TransitBodies = [CelestialBody.Sun, CelestialBody.Moon, CelestialBody.Mercury, CelestialBody.Mars,
                CelestialBody.Jupiter, CelestialBody.Saturn, CelestialBody.Pluto],
            NatalBodies = [CelestialBody.Sun, CelestialBody.Moon, CelestialBody.Venus],
            NatalJulianDayUt = CycleReferenceData.NatalJd,
            IncludeTransitPairs = true,
            Aspects = [AspectType.Conjunction, AspectType.Sextile, AspectType.Square, AspectType.Trine, AspectType.Opposition],
            StartJd = 2461041.5, // 2026-01-01
            EndJd = 2461041.5 + 365,
        };
        CycleSearchResult result = new CycleSearch(_eph).Run(query);
        Assert.NotEmpty(result.Events);
        var zodiac = ZodiacSettings.Tropical;
        foreach (CycleEvent e in result.Events)
        {
            double lonA = _eph.Calculate(e.JulianDayUt, e.Transit, CalculationOptions.Geocentric(zodiac)).Longitude;
            double lonB = e.TargetIsNatal
                ? _eph.Calculate(CycleReferenceData.NatalJd, e.Target, CalculationOptions.Geocentric(zodiac)).Longitude
                : _eph.Calculate(e.JulianDayUt, e.Target, CalculationOptions.Geocentric(zodiac)).Longitude;
            double residual = Math.Abs(AngleMath.Normalize180(lonA - lonB - e.PhaseAngle)) * 3600;
            Assert.True(residual < 0.001, $"{e.Transit}→{e.Target} {e.PhaseAngle}°: {residual}\"");
        }

        // Ordenados y sin duplicados.
        for (int i = 1; i < result.Events.Length; i++)
            Assert.True(result.Events[i].JulianDayUt >= result.Events[i - 1].JulianDayUt);
        // La Luna cruza cada ángulo de cada punto natal unas 13 veces al año.
        int moonOnNatalSun = result.Events.Count(e =>
            e.Transit == CelestialBody.Moon && e.Target == CelestialBody.Sun && e.TargetIsNatal && e.PhaseAngle == 0);
        Assert.InRange(moonOnNatalSun, 13, 14);
    }

    [Fact]
    public void Groups_retrograde_repetitions_into_series()
    {
        CycleSearchResult jupSat = new CycleSearch(_eph).Run(QueryFor(Case("JupiterSaturnConjunctions")));
        // 1980–81: triple conjunción; 2000 y 2020: sencillas.
        Assert.Equal([1, 2, 3, 1, 1], jupSat.Events.Select(e => e.Pass));
        Assert.Equal([3, 3, 3, 1, 1], jupSat.Events.Select(e => e.PassCount));
        Assert.Equal(3, jupSat.SeriesCount);
        Assert.Equal(1, jupSat.RepeatedSeriesCount);

        CycleSearchResult uraPlu = new CycleSearch(_eph).Run(QueryFor(Case("UranusPlutoSquares")));
        Assert.All(uraPlu.Events, e => Assert.Equal(7, e.PassCount));
        Assert.Equal(Enumerable.Range(1, 7), uraPlu.Events.Select(e => e.Pass));
        Assert.All(uraPlu.Events, e => Assert.True(e.IsWaxing));

        // Venus–Sol: fase acotada, cada conjunción (inferior o superior) es un evento aislado.
        CycleSearchResult venusSun = new CycleSearch(_eph).Run(QueryFor(Case("SunVenusConjunctions")));
        Assert.All(venusSun.Events, e => Assert.Equal(1, e.PassCount));
    }

    [Fact]
    public void Sidereal_changes_returns_to_natal_points_but_not_transit_pairs()
    {
        CycleReferenceCase tropical = Case("SaturnReturnNatal1902");
        CycleReferenceCase lahiri = Case("SaturnReturnNatal1902Lahiri");
        // Entre 1902 y 1931 la ayanamsa crece ~0,4°: Saturno (≈0,12°/día) tarda unos 3,5 días más en volver al
        // punto natal sideral.
        double delay = lahiri.Events[0].JulianDayUt - tropical.Events[0].JulianDayUt;
        Assert.InRange(delay, 2.0, 5.0);

        CycleReferenceCase pair = Case("JupiterSaturnConjunctions");
        CycleQuery q = QueryFor(pair);
        CycleSearchResult trop = new CycleSearch(_eph).Run(q);
        CycleSearchResult sid = new CycleSearch(_eph).Run(new CycleQuery
        {
            TransitBodies = q.TransitBodies, IncludeTransitPairs = true, Aspects = q.Aspects, StartJd = q.StartJd,
            EndJd = q.EndJd, Zodiac = ZodiacSettings.Sidereal(Ayanamsa.Lahiri),
        });
        Assert.Equal(trop.Events.Length, sid.Events.Length);
        for (int i = 0; i < trop.Events.Length; i++)
            Assert.True(Math.Abs(trop.Events[i].JulianDayUt - sid.Events[i].JulianDayUt) * 86400 < 1);
    }

    [Theory]
    [InlineData(new CelestialBody[0], "tránsito")]
    [InlineData(new[] { CelestialBody.Mars }, "punto natal")]
    public void Validation_rejects_incomplete_queries(CelestialBody[] transits, string fragment)
    {
        var q = new CycleQuery { TransitBodies = transits, Aspects = [AspectType.Square], StartJd = 0, EndJd = 10 };
        Assert.Contains(fragment, q.Validate());
        Assert.Throws<ArgumentException>(() => new CycleSearch(_eph).Run(q));
    }

    [Fact]
    public void Out_of_range_dates_report_the_ephemeris_error()
    {
        var q = new CycleQuery
        {
            TransitBodies = [CelestialBody.Jupiter, CelestialBody.Saturn], IncludeTransitPairs = true,
            Aspects = [AspectType.Conjunction], StartJd = 2597641.5 + 100, EndJd = 2597641.5 + 400,
        };
        Assert.Throws<EphemerisException>(() => new CycleSearch(_eph).Run(q));
    }

    [Fact]
    public void Job_runs_in_background_and_publishes_the_result()
    {
        using var job = new CycleSearchJob(_eph);
        job.Start(QueryFor(Case("UranusPlutoSquares")));
        var deadline = DateTime.UtcNow.AddSeconds(60);
        while (job.State == CycleSearchState.Running && DateTime.UtcNow < deadline)
            System.Threading.Thread.Sleep(10);
        Assert.Equal(CycleSearchState.Completed, job.State);
        Assert.Equal(7, job.Result!.Events.Length);
        Assert.Equal(1.0, job.Progress);
    }

    private static CycleReferenceCase Case(string name) => CycleReferenceData.Cases.Single(x => x.Name == name);

    private static CycleQuery QueryFor(CycleReferenceCase c)
    {
        var aspects = new List<AspectType>();
        foreach (int angle in c.Angles)
        {
            AspectType a = CycleSearch.AspectOf(angle);
            if (!aspects.Contains(a)) aspects.Add(a);
        }

        return new CycleQuery
        {
            TransitBodies = c.Natal ? [c.Transit] : [c.Transit, c.Target],
            NatalBodies = c.Natal ? [c.Target] : [],
            NatalJulianDayUt = c.Natal ? CycleReferenceData.NatalJd : null,
            IncludeTransitPairs = !c.Natal,
            Aspects = aspects.ToArray(),
            StartJd = c.StartJd,
            EndJd = c.EndJd,
            Zodiac = c.Lahiri ? ZodiacSettings.Sidereal(Ayanamsa.Lahiri) : ZodiacSettings.Tropical,
        };
    }
}
