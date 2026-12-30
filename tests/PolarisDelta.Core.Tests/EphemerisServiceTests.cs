using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using Xunit;

namespace PolarisDelta.Core.Tests;

[Collection(EphemerisCollection.Name)]
public sealed class EphemerisServiceTests
{
    private readonly EphemerisService _eph;

    public EphemerisServiceTests(EphemerisFixture fixture)
    {
        _eph = fixture.Service;
    }

    [Fact]
    public void Utc_to_julian_day_ut1_is_within_a_second_of_utc()
    {
        double jd = _eph.UtcToJulianDayUt(new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc));
        Assert.True(Math.Abs(jd - 2451545.0) * 86400 < 1.0, $"JD {jd:F8}");
    }

    [Fact]
    public void Utc_to_julian_day_rejects_non_utc()
    {
        Assert.Throws<ArgumentException>(() => _eph.UtcToJulianDayUt(new DateTime(2000, 1, 1)));
    }

    [Fact]
    public void Date_outside_se1_range_is_an_error_not_a_silent_moshier_fallback()
    {
        // sepl_12/sepl_18 cubren 1200–2400; en 1100 Swiss Ephemeris caería a Moshier sin fallar.
        double jd = _eph.JulianDay(1100, 6, 1, 0);
        bool ok = _eph.TryCalculate(jd, CelestialBody.Mars, CalculationOptions.Geocentric(ZodiacSettings.Tropical),
            out _, out string? error);
        Assert.False(ok);
        Assert.Contains("no disponible", error);
    }

    [Fact]
    public void Nodes_have_real_speed()
    {
        // Defecto del prototipo: los nodos se calculaban sin SEFLG_SPEED y salían siempre "Directo".
        double jd = _eph.JulianDay(2001, 1, 1, 20);
        var tropical = CalculationOptions.Geocentric(ZodiacSettings.Tropical);
        Assert.True(_eph.Calculate(jd, CelestialBody.MeanNode, tropical).IsRetrograde);
        Assert.NotEqual(0, _eph.Calculate(jd, CelestialBody.TrueNode, tropical).LongitudeSpeed);
        Assert.NotEqual(0, _eph.Calculate(jd, CelestialBody.TrueLilith, tropical).LongitudeSpeed);
    }

    [Fact]
    public void Sidereal_equals_tropical_minus_ayanamsa()
    {
        double jd = _eph.JulianDay(2026, 12, 10, 0);
        double ayanamsa = _eph.GetAyanamsa(jd, Ayanamsa.Lahiri);
        Assert.InRange(ayanamsa, 24.0, 24.5);
        double tropical = _eph.Calculate(jd, CelestialBody.Sun, CalculationOptions.Geocentric(ZodiacSettings.Tropical)).Longitude;
        double sidereal = _eph.Calculate(jd, CelestialBody.Sun,
            CalculationOptions.Geocentric(ZodiacSettings.Sidereal(Ayanamsa.Lahiri))).Longitude;
        // swe_get_ayanamsa_ex_ut incluye nutación igual que SEFLG_SIDEREAL; diferencia < 1".
        Arcsec.AngleEqual(tropical - ayanamsa, sidereal, 1.0, "Sol sideral");
    }

    [Fact]
    public void Switching_zodiac_does_not_leak_global_state()
    {
        double jd = _eph.JulianDay(2026, 12, 10, 0);
        var tropical = CalculationOptions.Geocentric(ZodiacSettings.Tropical);
        double before = _eph.Calculate(jd, CelestialBody.Moon, tropical).Longitude;
        _eph.Calculate(jd, CelestialBody.Moon, CalculationOptions.Geocentric(ZodiacSettings.Sidereal(Ayanamsa.Raman)));
        _eph.Calculate(jd, CelestialBody.Moon, new CalculationOptions(ZodiacSettings.Tropical, new GeoLocation(60, 10)));
        Assert.Equal(before, _eph.Calculate(jd, CelestialBody.Moon, tropical).Longitude);
    }

    [Fact]
    public void Polar_placidus_fails_loudly()
    {
        double jd = _eph.JulianDay(2026, 12, 10, 0);
        // Por encima del círculo polar Placidus no está definido: debe lanzar o devolver otro sistema, nunca 0°.
        try
        {
            HouseCusps h = _eph.CalculateHouses(jd, new GeoLocation(78.22, 15.65), HouseSystem.Placidus,
                ZodiacSettings.Tropical);
            // Swiss Ephemeris cae a Porphyry y lo indica con retorno de error.
            Assert.Fail($"Se esperaba EphemerisException, ASC={h.Ascendant}");
        }
        catch (EphemerisException)
        {
        }
    }

    [Fact]
    public void Disposed_service_throws()
    {
        var local = new EphemerisService(EphemerisFixture.FindEpheDirectory());
        local.Dispose();
        local.Dispose(); // idempotente
        Assert.Throws<ObjectDisposedException>(() => local.JulianDay(2000, 1, 1, 0));
    }

    [Fact]
    public void Switching_between_the_1200_and_1800_files_gives_the_same_positions_as_a_fresh_service()
    {
        // SwissEphNet 2.8 no libera el búfer de un cuerpo al cambiar de fichero .se1: de sepl_18 a sepl_12 lanzaba
        // IndexOutOfRangeException (Júpiter, Saturno) y, tras leer los dos, devolvía valores corruptos.
        var tropical = CalculationOptions.Geocentric(ZodiacSettings.Tropical);
        double[] instants =
        [
            _eph.JulianDay(2001, 1, 1, 20), _eph.JulianDay(1650, 1, 30, 9.5), _eph.JulianDay(2026, 6, 1, 0),
            2378496.5, // 1800-01-01 0h UT: el tiempo de luz cae en sepl_12 y el instante en sepl_18.
            _eph.JulianDay(1802, 7, 1, 0), _eph.JulianDay(1201, 3, 15, 6.25),
        ];
        foreach (double jd in instants)
        {
            foreach (CelestialBody body in CelestialBodies.Planets)
            {
                double value = _eph.Calculate(jd, body, tropical).Longitude;
                using var fresh = new EphemerisService(_eph.EphemerisDirectory);
                Arcsec.AngleEqual(fresh.Calculate(jd, body, tropical).Longitude, value, 0.05, $"{body} JD {jd}");
            }
        }

        // Swiss Ephemeris C 2.10.03 (pyswisseph) en el borde: Júpiter a 1800-01-01 0h UT.
        Arcsec.AngleEqual(84.52707119349756, _eph.Calculate(2378496.5, CelestialBody.Jupiter, tropical).Longitude,
            1.0, "Júpiter 1800-01-01");
    }
}
