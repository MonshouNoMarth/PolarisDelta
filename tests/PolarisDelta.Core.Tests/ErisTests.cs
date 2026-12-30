using System;
using System.IO;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Timeline;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>Eris, asteroide (136199): único cuerpo con fichero propio, <c>ephe/ast136/s136199.se1</c>.</summary>
[Collection(EphemerisCollection.Name)]
public sealed class ErisTests
{
    private const double Tolerance = 1.0;

    private static readonly CalculationOptions Tropical = CalculationOptions.Geocentric(ZodiacSettings.Tropical);

    private readonly EphemerisService _eph;

    public ErisTests(EphemerisFixture fixture)
    {
        _eph = fixture.Service;
    }

    [Fact]
    public void Positions_match_swiss_ephemeris_c_within_one_arcsecond()
    {
        foreach (var r in ErisReferenceData.Cases)
        {
            CompareWith(r, r.Tropical, ZodiacSettings.Tropical);
            CompareWith(r, r.Lahiri, ZodiacSettings.Sidereal(Ayanamsa.Lahiri));
        }
    }

    private void CompareWith((int Year, double JulianDayUt, double Tropical, double Lahiri, double Latitude,
        double Declination, double Speed) r, double longitude, ZodiacSettings zodiac)
    {
        BodyPosition p = _eph.Calculate(r.JulianDayUt, CelestialBody.Eris, CalculationOptions.Geocentric(zodiac));
        string what = $"Eris {r.Year} {zodiac.Mode}";
        Arcsec.AngleEqual(longitude, p.Longitude, Tolerance, what + " longitud");
        Arcsec.ValueEqual(r.Latitude, p.Latitude, Tolerance, what + " latitud");
        Arcsec.ValueEqual(r.Declination, p.Declination, Tolerance, what + " declinación");
        // La velocidad sideral descuenta la de la ayanamsa: solo se tabula la tropical.
        if (!zodiac.IsSidereal) Arcsec.ValueEqual(r.Speed, p.LongitudeSpeed, Tolerance, what + " velocidad");
    }

    /// <summary>
    /// Efeméride publicada por Astrodienst (https://www.astro.com/swisseph/eris.htm): longitud y latitud
    /// eclípticas redondeadas al minuto de arco.
    /// </summary>
    [Theory]
    [InlineData(1900, 1, 1, 351, 35, -32, 55)]
    [InlineData(1900, 2, 10, 351, 56, -32, 43)]
    [InlineData(1947, 11, 21, 5, 55, -25, 7)]
    [InlineData(1947, 12, 31, 5, 48, -24, 56)]
    [InlineData(1948, 2, 29, 6, 11, -24, 42)]
    public void Positions_match_the_ephemeris_published_by_astrodienst(int year, int month, int day, int degrees,
        int minutes, int latitudeDegrees, int latitudeMinutes)
    {
        BodyPosition p = _eph.Calculate(_eph.JulianDay(year, month, day, 0), CelestialBody.Eris, Tropical);
        Arcsec.AngleEqual(degrees + minutes / 60.0, p.Longitude, 31, "longitud");
        Arcsec.ValueEqual(latitudeDegrees - latitudeMinutes / 60.0, p.Latitude, 31, "latitud");
    }

    [Fact]
    public void Missing_file_is_reported_and_skipped_instead_of_zero_aries()
    {
        string directory = Directory.CreateTempSubdirectory("polaris-ephe-").FullName;
        try
        {
            foreach (string name in (string[])["sepl_18.se1", "semo_18.se1"])
                File.Copy(Path.Combine(EphemerisFixture.FindEpheDirectory(), name), Path.Combine(directory, name));
            using var service = new EphemerisService(directory);
            double jd = service.JulianDay(2026, 12, 10, 0);
            Assert.False(service.TryCalculate(jd, CelestialBody.Eris, Tropical, out _, out string? error));
            Assert.Contains("s136199", error);

            var timeline = new SkyTimeline(service, new SkyTimelineOptions { HalfSpanDays = 2 });
            timeline.Build(jd);
            Assert.Contains("Eris", Assert.Single(timeline.Unavailable));
            var frame = new ChartFrame();
            Assert.True(timeline.TryEvaluate(jd, ZodiacMode.Tropical, frame));
            Assert.Equal(CelestialBodies.All.Length - 1, frame.Count);
            Assert.False(frame.TryGet(CelestialBody.Eris, out _));
        }
        finally
        {
            Directory.Delete(directory, true);
        }
    }
}
