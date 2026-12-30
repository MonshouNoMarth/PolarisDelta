using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Modules;
using PolarisDelta.Core.Timeline;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// Parte de la Fortuna y estrellas fijas en <see cref="ChartFrame"/> (tabla y rueda de la escena principal): mismos
/// valores que la carta calculada con <see cref="ChartCalculator"/> y sin asignaciones por frame.
/// </summary>
[Collection(EphemerisCollection.Name)]
public sealed class FortuneAndStarsTests
{
    private static readonly GeoLocation Madrid = new(40.4165, -3.70256, 667);
    private readonly EphemerisService _eph;
    private readonly ChartCalculator _calc;

    public FortuneAndStarsTests(EphemerisFixture fixture)
    {
        _eph = fixture.Service;
        _calc = new ChartCalculator(fixture.Service);
    }

    [Fact]
    public void Copied_chart_keeps_fortune_sect_and_fixed_stars()
    {
        foreach (int hour in new[] { 3, 15 }) // nocturna y diurna
        {
            var birth = new BirthData(new DateTime(2001, 1, 1, hour, 0, 0), "Europe/Madrid", Madrid);
            Chart natal = new PersonalModule(_calc).Natal(birth, HouseSystem.Placidus, ZodiacSettings.Tropical);
            var frame = new ChartFrame();
            frame.CopyFrom(natal);

            Assert.True(frame.TryGetFortune(out double fortune, out bool isDay));
            Assert.Equal(natal.PartOfFortune!.Value, fortune, 12);
            Assert.Equal(natal.IsDayChart!.Value, isDay);
            Assert.Equal(hour == 15, isDay);
            Assert.Equal(PersonalModule.DefaultFixedStars.Length, frame.FixedStarCount);
            for (int i = 0; i < frame.FixedStarCount; i++)
            {
                Assert.Equal(natal.FixedStars[i].Name, frame.FixedStars[i].Name);
                Assert.Equal(natal.FixedStars[i].Longitude, frame.FixedStars[i].Longitude);
            }
        }
    }

    [Fact]
    public void Moving_sky_fortune_matches_direct_chart_and_does_not_allocate()
    {
        var timeline = new SkyTimeline(_eph, new SkyTimelineOptions
        {
            HouseLocation = Madrid,
            HouseSystem = HouseSystem.Placidus,
            HalfSpanDays = 2,
        });
        double center = _eph.JulianDay(2026, 12, 21, 0);
        timeline.Build(center);
        var frame = new ChartFrame();
        Assert.False(frame.TryGetFortune(out _, out _)); // vacío: sin casas

        var random = new Random(7);
        for (int n = 0; n < 50; n++)
        {
            double jd = timeline.StartJd + random.NextDouble() * (timeline.EndJd - timeline.StartJd);
            Assert.True(timeline.TryEvaluate(jd, ZodiacMode.Tropical, frame));
            Assert.True(frame.TryGetFortune(out double fortune, out bool isDay));
            Assert.Equal(0, frame.FixedStarCount);

            JulianDate.FromJulianDay(jd, out int y, out int mo, out int d, out int h, out int mi, out int s);
            // El cálculo directo parte de UTC con resolución de 1 s: la Luna se mueve ~0,5"/s.
            double exactJd = _eph.UtcToJulianDayUt(new DateTime(y, mo, d, h, mi, s, DateTimeKind.Utc));
            Assert.True(timeline.TryEvaluate(exactJd, ZodiacMode.Tropical, frame));
            Assert.True(frame.TryGetFortune(out fortune, out isDay));
            Chart direct = _calc.Calculate(new ChartRequest(new DateTime(y, mo, d, h, mi, s, DateTimeKind.Utc))
            {
                Location = Madrid,
                HouseSystem = HouseSystem.Placidus,
            });
            Assert.Equal(direct.IsDayChart!.Value, isDay);
            Arcsec.AngleEqual(direct.PartOfFortune!.Value, fortune, 1, "Fortuna interpolada");
        }

        long before = GC.GetAllocatedBytesForCurrentThread();
        double sum = 0;
        for (int i = 0; i < 1000; i++)
        {
            timeline.TryEvaluate(center + i * 1e-3, ZodiacMode.Tropical, frame);
            if (frame.TryGetFortune(out double f, out _)) sum += f;
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
        Assert.True(sum > 0);
    }
}
