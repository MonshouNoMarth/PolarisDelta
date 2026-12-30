using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Modules;
using Xunit;

namespace PolarisDelta.Core.Tests;

[Collection(EphemerisCollection.Name)]
public sealed class ModuleTests
{
    private static readonly GeoLocation Madrid = new(40.4168, -3.7038, 650);
    private readonly ChartCalculator _calc;

    public ModuleTests(EphemerisFixture fixture)
    {
        _calc = new ChartCalculator(fixture.Service);
    }

    [Fact]
    public void World_snapshot_includes_mercury_and_eris()
    {
        Chart chart = new WorldModule(_calc).Snapshot(new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc),
            ZodiacSettings.Tropical);
        Assert.True(chart.TryGet(CelestialBody.Mercury, out _));
        Assert.True(chart.TryGet(CelestialBody.Eris, out _));
        Assert.Empty(chart.Unavailable);
        Assert.Null(chart.Houses);
        Assert.Null(chart.PartOfFortune);
        for (int i = 1; i < chart.Aspects.Length; i++)
            Assert.True(chart.Aspects[i - 1].Orb <= chart.Aspects[i].Orb);
    }

    [Fact]
    public void Natal_chart_converts_local_time_and_computes_night_fortune()
    {
        var birth = new BirthData(new DateTime(2001, 1, 1, 21, 0, 0), "Europe/Madrid", Madrid);
        Chart natal = new PersonalModule(_calc).Natal(birth, HouseSystem.Placidus, ZodiacSettings.Tropical);

        Assert.Equal(new DateTime(2001, 1, 1, 20, 0, 0, DateTimeKind.Utc), natal.Utc);
        HouseCusps h = Assert.NotNull(natal.Houses);
        // Referencia swetest (21:10 UT1); UTC difiere de UT1 < 1 s → ASC < 15".
        Arcsec.AngleEqual(138.773952, h.Ascendant, 15, "ASC natal");
        Assert.False(natal.IsDayChart);
        Assert.True(natal.TryGet(CelestialBody.Sun, out ChartPoint sun));
        Assert.True(natal.TryGet(CelestialBody.Moon, out ChartPoint moon));
        Assert.Equal(5, sun.House); // Sol 281.48°, cúspide V 255.99°, cúspide VI 289.63°
        Assert.Equal(AngleMath.Normalize360(h.Ascendant + sun.Position.Longitude - moon.Position.Longitude),
            natal.PartOfFortune!.Value, 9);
        Assert.Equal(PersonalModule.DefaultFixedStars.Length, natal.FixedStars.Length);
        Assert.Equal(4, natal.RoyalStars.Length);
    }

    [Fact]
    public void Country_and_city_differ_because_location_is_really_used()
    {
        var module = new PlaceModule(_calc);
        var utc = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc);
        Chart spain = module.Country(utc, new GeoLocation(40.46, -3.75), HouseSystem.Placidus, ZodiacSettings.Tropical);
        Chart madrid = module.City(utc, new GeoLocation(40.41, -3.70, 650), HouseSystem.Placidus, ZodiacSettings.Tropical);

        Assert.NotEqual(spain.Houses!.Value.Ascendant, madrid.Houses!.Value.Ascendant);
        // La Luna topocéntrica se desplaza por paralaje (hasta ~1°) respecto a la geocéntrica.
        spain.TryGet(CelestialBody.Moon, out ChartPoint geo);
        madrid.TryGet(CelestialBody.Moon, out ChartPoint topo);
        Assert.True(AngleMath.Separation(geo.Position.Longitude, topo.Position.Longitude) > 0.1);
    }

    [Fact]
    public void Transits_use_natal_houses_and_cross_aspects()
    {
        var birth = new BirthData(new DateTime(2001, 1, 1, 21, 0, 0), "Europe/Madrid", Madrid);
        var personal = new PersonalModule(_calc);
        Chart natal = personal.Natal(birth, HouseSystem.Placidus, ZodiacSettings.Tropical);
        Transits t = personal.Transits(natal, new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc));

        foreach (ChartPoint p in t.PointsInNatalHouses)
            Assert.Equal(natal.Houses!.Value.HouseOf(p.Position.Longitude), p.House);
        Assert.NotEmpty(t.AspectsToNatal);
    }

    [Fact]
    public void Sidereal_chart_shifts_by_ayanamsa()
    {
        var utc = new DateTime(2026, 12, 10, 0, 0, 0, DateTimeKind.Utc);
        var world = new WorldModule(_calc);
        world.Snapshot(utc, ZodiacSettings.Tropical).TryGet(CelestialBody.Saturn, out ChartPoint t);
        world.Snapshot(utc, ZodiacSettings.Sidereal(Ayanamsa.Lahiri)).TryGet(CelestialBody.Saturn, out ChartPoint s);
        Assert.InRange(AngleMath.Normalize360(t.Position.Longitude - s.Position.Longitude), 24.0, 24.5);
    }
}
