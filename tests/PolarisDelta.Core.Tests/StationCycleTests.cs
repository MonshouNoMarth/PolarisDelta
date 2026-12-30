using System;
using System.Collections.Generic;
using System.Linq;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Cycles;
using PolarisDelta.Core.Ephemeris;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// Estaciones que tocan el aspecto sin cruzarlo frente a Swiss Ephemeris C 2.10.03 (barrido independiente de la
/// velocidad relativa con pyswisseph): mismos eventos, misma distancia al aspecto (&lt; 1") e instante de la estación.
/// </summary>
[Collection(EphemerisCollection.Name)]
public sealed class StationCycleTests
{
    private readonly EphemerisService _eph;

    public StationCycleTests(EphemerisFixture fixture)
    {
        _eph = fixture.Service;
    }

    public static TheoryData<string> CaseNames()
    {
        var data = new TheoryData<string>();
        foreach (StationReferenceCase c in CycleReferenceData.StationCases) data.Add(c.Name);
        return data;
    }

    [Theory]
    [MemberData(nameof(CaseNames))]
    public void Finds_the_same_stations_as_swiss_ephemeris_c(string name)
    {
        StationReferenceCase c = CycleReferenceData.StationCases.Single(x => x.Name == name);
        CycleSearchResult result = new CycleSearch(_eph).Run(QueryFor(c));
        CycleEvent[] stations = result.Events.Where(e => e.IsStation).ToArray();

        Assert.Equal(c.Events.Length, stations.Length);
        Assert.Equal(stations.Length, result.StationCount);
        // Mismo orden que el generador: por instante; en el mismo instante (una estación cerca de dos puntos),
        // por referencia.
        CycleEvent[] ordered = stations.OrderBy(e => Math.Round(e.JulianDayUt, 3)).ThenBy(e => e.Target).ToArray();
        for (int i = 0; i < c.Events.Length; i++)
        {
            StationReferenceEvent expected = c.Events[i];
            CycleEvent actual = ordered[i];
            Assert.Equal(expected.Target, actual.Target);
            Assert.Equal(expected.Angle, actual.PhaseAngle);
            Assert.Equal(c.Natal, actual.TargetIsNatal);
            Assert.Equal(1, actual.PassCount);
            Assert.Equal(0, actual.ResidualArcsec);
            double offsetArcsec = Math.Abs(actual.Offset - expected.Offset) * 3600;
            Assert.True(offsetArcsec < 1.0, $"{c.Name} #{i}: distancia al aspecto {offsetArcsec:F3}\"");
            // El instante de una estación está mal condicionado (velocidad 0): se pide menos de 1 minuto (hoy < 3 s).
            double minutes = Math.Abs(actual.JulianDayUt - expected.JulianDayUt) * 1440;
            Assert.True(minutes < 1, $"{c.Name} #{i}: Δt {minutes:F2} min");
            Assert.True(Math.Abs(actual.RelativeSpeed) < 1e-4, $"{c.Name} #{i}: velocidad {actual.RelativeSpeed}");
            Assert.True(Math.Abs(actual.Offset) <= c.Orb && Math.Abs(actual.Offset) > 0);
        }
    }

    [Fact]
    public void Stations_are_off_by_default_and_do_not_change_crossings()
    {
        StationReferenceCase c = CycleReferenceData.StationCases.Single(x => x.Name == "MarsStationsNearNatalPoints1902");
        CycleQuery with = QueryFor(c);
        CycleQuery without = new()
        {
            TransitBodies = with.TransitBodies, NatalBodies = with.NatalBodies, NatalJulianDayUt = with.NatalJulianDayUt,
            Aspects = with.Aspects, StartJd = with.StartJd, EndJd = with.EndJd, Zodiac = with.Zodiac,
        };
        CycleSearchResult a = new CycleSearch(_eph).Run(with);
        CycleSearchResult b = new CycleSearch(_eph).Run(without);
        Assert.Equal(0, b.StationCount);
        Assert.DoesNotContain(b.Events, e => e.IsStation);
        Assert.Equal(b.Events.Select(e => e.JulianDayUt), a.Events.Where(e => !e.IsStation).Select(e => e.JulianDayUt));
        Assert.Equal(b.MaxResidualArcsec, a.MaxResidualArcsec);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(10.5)]
    [InlineData(double.NaN)]
    public void Validation_rejects_bad_orbs(double orb)
    {
        var q = new CycleQuery
        {
            TransitBodies = [CelestialBody.Mars, CelestialBody.Jupiter], IncludeTransitPairs = true,
            Aspects = [AspectType.Square], StartJd = 2461041.5, EndJd = 2461041.5 + 30, StationOrb = orb,
        };
        Assert.Contains("orbe", q.Validate());
    }

    private static CycleQuery QueryFor(StationReferenceCase c)
    {
        var aspects = new List<AspectType>();
        foreach (int angle in c.Angles)
        {
            AspectType a = CycleSearch.AspectOf(angle);
            if (!aspects.Contains(a)) aspects.Add(a);
        }

        return new CycleQuery
        {
            TransitBodies = c.Natal ? [c.Transit] : [c.Transit, .. c.Targets],
            NatalBodies = c.Natal ? c.Targets : [],
            NatalJulianDayUt = c.Natal ? CycleReferenceData.NatalJd : null,
            IncludeTransitPairs = !c.Natal,
            Aspects = aspects.ToArray(),
            StationOrb = c.Orb,
            StartJd = c.StartJd,
            EndJd = c.EndJd,
            Zodiac = c.Lahiri ? ZodiacSettings.Sidereal(Ayanamsa.Lahiri) : ZodiacSettings.Tropical,
        };
    }
}
