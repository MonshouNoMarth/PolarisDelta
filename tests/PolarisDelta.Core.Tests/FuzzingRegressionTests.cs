using System;
using System.Collections.Generic;
using System.Linq;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Modules;
using PolarisDelta.Core.Timeline;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// Un test por cada fallo que encontraron las pruebas diferenciales (<c>docs/VERIFICACION.md</c>). Los valores esperados son de
/// Swiss Ephemeris C 2.10.03.
/// </summary>
[Collection(EphemerisCollection.Name)]
public sealed class FuzzingRegressionTests
{
    private const double J2000 = 2451545.0;

    private readonly EphemerisService _eph;

    public FuzzingRegressionTests(EphemerisFixture fixture)
    {
        _eph = fixture.Service;
    }

    [Theory]
    [InlineData("Spica")]
    [InlineData("1")]
    [InlineData("Aldebaran")]
    public void Star_based_ayanamsas_survive_loading_a_fixed_star(string star)
    {
        // Servicio propio: el fallo dependía de qué se hubiera pedido antes.
        using var service = new EphemerisService(EphemerisFixture.FindEpheDirectory());
        (Ayanamsa Ayanamsa, double Sun)[] expected =
            [(Ayanamsa.TrueCitra, 256.53277055), (Ayanamsa.TrueRevati, 260.32762687), (Ayanamsa.TruePushya, 257.64569685)];
        for (int round = 0; round < 2; round++)
        {
            Assert.True(service.TryCalculateFixedStar(J2000, star, ZodiacSettings.Tropical, out _, out string? error), error);
            foreach ((Ayanamsa ayanamsa, double sun) in expected)
            {
                BodyPosition p = service.Calculate(J2000, CelestialBody.Sun, new CalculationOptions(ZodiacSettings.Sidereal(ayanamsa)));
                Arcsec.AngleEqual(sun, p.Longitude, 0.5, $"{ayanamsa} tras cargar {star}");
            }
        }
    }

    [Theory]
    [InlineData(Ayanamsa.DeLuce, 27.811882913719014)]
    [InlineData(Ayanamsa.Aldebaran15Tau, 24.755054021032006)]
    public void Ayanamsa_constants_are_those_of_the_current_library(Ayanamsa ayanamsa, double expected)
    {
        Arcsec.AngleEqual(expected, _eph.GetAyanamsa(J2000, ayanamsa), 0.01, ayanamsa.ToString());
    }

    [Fact]
    public void Placidus_converges_next_to_the_polar_circle()
    {
        double[] expected =
        [
            106.42968658566144, 109.89201019999774, 115.08846074270896, 123.83981759417964, 141.92895166764413, 199.88438563983516,
            286.42968658566144, 289.89201019999774, 295.08846074270895, 303.83981759417964, 321.92895166764413, 19.884385639835163,
        ];
        HouseCusps h = _eph.CalculateHouses(J2000, new GeoLocation(66.5, 25.7), HouseSystem.Placidus, ZodiacSettings.Tropical);
        for (int i = 0; i < 12; i++) Arcsec.AngleEqual(expected[i], h[i + 1], 0.05, $"Cúspide {i + 1}");
    }

    [Fact]
    public void Timeline_projects_on_the_j2000_ecliptic()
    {
        // 1585: la eclíptica de la fecha se separa ~195" de la de J2000, y restar la ayanamsa no basta.
        const double jd = 2300000.5;
        var timeline = new SkyTimeline(_eph, new SkyTimelineOptions
        {
            Bodies = [CelestialBody.Moon, CelestialBody.Saturn], AspectBodies = [], HouseLocation = new GeoLocation(40.4, -3.7),
            HouseSystem = HouseSystem.Placidus, Ayanamsa = Ayanamsa.J2000, HalfSpanDays = 1,
        });
        timeline.Build(jd);
        var frame = new ChartFrame();
        Assert.True(timeline.TryEvaluate(jd, ZodiacMode.Sidereal, frame));
        ReadOnlySpan<BodyPosition> p = frame.Positions;
        Arcsec.AngleEqual(331.07441726341835, p[0].Longitude, 1, "Luna");
        Arcsec.ValueEqual(4.9495025875349077, p[0].Latitude, 1, "Latitud de la Luna");
        Arcsec.AngleEqual(8.164863306886323, p[1].Longitude, 1, "Saturno");
        Arcsec.ValueEqual(-2.2830840807563821, p[1].Latitude, 1, "Latitud de Saturno");
        HouseCusps h = frame.Houses;
        Arcsec.AngleEqual(215.37924007546809, h.Ascendant, 1, "ASC");
        Arcsec.AngleEqual(130.77003180278814, h.Midheaven, 1, "MC");
        Arcsec.AngleEqual(275.89413551492856, h[3], 1, "Cúspide III");
    }

    [Fact]
    public void Whole_sign_cusps_are_sign_boundaries_in_every_zodiac()
    {
        var place = new GeoLocation(40.4, -3.7);
        IEnumerable<ZodiacSettings> zodiacs = Enum.GetValues<Ayanamsa>().Select(ZodiacSettings.Sidereal).Append(ZodiacSettings.Tropical);
        foreach (ZodiacSettings zodiac in zodiacs)
        {
            HouseCusps h = _eph.CalculateHouses(2300000.5, place, HouseSystem.WholeSign, zodiac);
            for (int i = 1; i <= 12; i++)
                Assert.Equal((Math.Floor(h.Ascendant / 30) * 30 + 30 * (i - 1)) % 360, h[i], 9);
        }
    }

    [Theory]
    [InlineData(double.NaN)]
    [InlineData(double.PositiveInfinity)]
    [InlineData(double.MinValue)]
    [InlineData(1e300)]
    public void Impossible_instants_are_declared_errors(double jd)
    {
        foreach (CelestialBody body in Enum.GetValues<CelestialBody>())
        {
            Assert.False(_eph.TryCalculate(jd, body, new CalculationOptions(ZodiacSettings.Tropical), out _, out string? error), body.ToString());
            Assert.False(string.IsNullOrEmpty(error));
        }

        Assert.Throws<EphemerisException>(() =>
            _eph.CalculateHouses(jd, new GeoLocation(40, -3), HouseSystem.Placidus, ZodiacSettings.Tropical));
        // El servicio sigue sirviendo después.
        Arcsec.AngleEqual(280.36891967, _eph.Calculate(J2000, CelestialBody.Sun, new CalculationOptions(ZodiacSettings.Tropical)).Longitude, 0.5, "Sol");
    }

    [Theory]
    [InlineData("Europe/Amsterdam", 1930, 1, 15, 0, 19, 32)]
    [InlineData("Europe/Madrid", 1890, 6, 1, 0, -14, -44)]
    [InlineData("Europe/Dublin", 1910, 6, 1, 0, -25, -21)]
    public void Historical_offsets_keep_their_seconds(string zone, int year, int month, int day, int hours, int minutes, int seconds)
    {
        var local = new DateTime(year, month, day, 12, 0, 0);
        Assert.Equal(DateTime.SpecifyKind(local - new TimeSpan(hours, minutes, seconds), DateTimeKind.Utc), CivilTime.ToUtc(local, zone));
    }

    /// <summary>DiffFuzz «progresiones», semilla 2: el día progresado se calculaba tras pasarlo a UTC y volver, y ese viaje
    /// movía el instante 1 s (y la Luna 0,54") la tarde del 16 de septiembre de 2033.</summary>
    [Fact]
    public void Progressed_day_does_not_go_through_the_calendar()
    {
        var calc = new ChartCalculator(_eph);
        Chart natal = calc.Calculate(new ChartRequest(_eph.JulianDayUtToUtc(2463774.562974586))
        {
            Zodiac = ZodiacSettings.Sidereal(Ayanamsa.DeLuce), Location = new GeoLocation(-35.29123728642764, 35.292685858575965),
            HouseSystem = HouseSystem.Alcabitius,
        });
        var progressions = new PersonalModule(calc).Progressions(natal);
        for (int i = 0; i < 400; i++)
        {
            double target = 2494064.388629911 + i * 0.37;
            Assert.Equal(progressions.ProgressedJulianDay(target), progressions.Calculate(target).ProgressedJulianDayUt);
        }

        // El viaje, en esa tarde del 16 de septiembre de 2033 y alrededor: ahora vuelve al mismo instante.
        for (double jd = 2463856.9; jd < 2463858.2; jd += 97.0 / 86400)
            Assert.True(Math.Abs(_eph.UtcToJulianDayUt(_eph.JulianDayUtToUtc(jd)) - jd) * 86400 < 1e-4, $"JD {jd}");
    }

    /// <summary>DiffFuzz «casas», semilla 2: en el polo el coseno del semiarco de Alcabitius se sale de [−1, 1] por redondeo.
    /// Swiss Ephemeris C lo acota; SwissEphNet 2.8 no, y las cúspides XI, XII, II y III (y sus opuestas) salían NaN.</summary>
    [Theory]
    [InlineData(2464578.5129877375, -90, -172.58906654668462, (int)Ayanamsa.TruePushya)]
    [InlineData(2464578.5129877375, -90, -172.58906654668462, -1)]
    [InlineData(2369324.429629487, 90, -35.4656735879675, -1)]
    [InlineData(2336768.3908013366, -90, -139.35481626510378, (int)Ayanamsa.Ushashashi)]
    public void Alcabitius_has_cusps_at_the_poles(double jd, double latitude, double longitude, int ayanamsa)
    {
        ZodiacSettings zodiac = ayanamsa < 0 ? ZodiacSettings.Tropical : ZodiacSettings.Sidereal((Ayanamsa)ayanamsa);
        HouseCusps h = _eph.CalculateHouses(jd, new GeoLocation(latitude, longitude), HouseSystem.Alcabitius, zodiac);
        for (int i = 1; i <= 12; i++)
        {
            Assert.True(double.IsFinite(h[i]), $"cúspide {i}");
            Arcsec.AngleEqual(h[i] + 180, h[i > 6 ? i - 6 : i + 6], 1e-6, $"cúspide opuesta a la {i}");
        }

        HouseCusps fromArmc = _eph.CalculateHousesFromArmc(h.Armc, latitude, _eph.TrueObliquity(jd), HouseSystem.Alcabitius);
        for (int i = 1; i <= 12; i++) Assert.True(double.IsFinite(fromArmc[i]), $"cúspide {i} desde el ARMC");
    }

    /// <summary>El caso acotado, con los valores de Swiss Ephemeris C 2.10.03 para el polo sur (JD 2464578.5129877375,
    /// tropical): semiarco diurno 0°, así que XI y XII coinciden con el MC y II y III quedan a 60° y 120° de AR del IC.</summary>
    [Fact]
    public void Alcabitius_degenerate_semi_arc_is_that_of_the_C_library()
    {
        const double jd = 2464578.5129877375, ascendant = 179.99999999974852, midheaven = 178.90262166595116;
        HouseCusps h = _eph.CalculateHouses(jd, new GeoLocation(-90, -172.58906654668462), HouseSystem.Porphyry, ZodiacSettings.Tropical);
        double obliquity = _eph.TrueObliquity(jd);
        double semiArc = Alcabitius.DegenerateSemiArc(-90, ascendant);
        Assert.Equal(0.0, semiArc);
        Assert.Equal(180.0, Alcabitius.DegenerateSemiArc(90, ascendant));
        Arcsec.AngleEqual(midheaven, Alcabitius.Cusp(11, h.Armc, obliquity, semiArc), 0.01, "XI");
        Arcsec.AngleEqual(midheaven, Alcabitius.Cusp(12, h.Armc, obliquity, semiArc), 0.01, "XII");
        Arcsec.AngleEqual(241.12512095777237, Alcabitius.Cusp(2, h.Armc, obliquity, semiArc), 0.01, "II");
        Arcsec.AngleEqual(296.95108781045843, Alcabitius.Cusp(3, h.Armc, obliquity, semiArc), 0.01, "III");
    }

    /// <summary>DiffFuzz «astrocartografía», semilla 2 (y «espacio local», semilla 1): el precálculo interpolado se apartaba
    /// hasta 8" del cálculo directo mientras un planeta pasa por detrás del Sol, donde Swiss Ephemeris aplica la desviación
    /// gravitatoria de la luz (±1,75" en el limbo, en pocas horas). Ahora esos intervalos se muestrean cada 45 minutos.</summary>
    [Theory]
    [InlineData(2392770.12, CelestialBody.Neptune)] // 30 de enero de 1839: el caso del fallo (3,8")
    [InlineData(2415728.27, CelestialBody.Uranus)] // 1901 (8,5")
    [InlineData(2452303.61, CelestialBody.Neptune)] // 2002 (8,4")
    [InlineData(2451673.70, CelestialBody.Mercury)] // 2000 (1,4")
    public void Timeline_follows_light_deflection_behind_the_Sun(double conjunction, CelestialBody body)
    {
        foreach (GeoLocation? observer in new GeoLocation?[] { null, new GeoLocation(40.4165, -3.70256, 650) })
        {
            var timeline = new SkyTimeline(_eph, new SkyTimelineOptions { Bodies = [body], AspectBodies = [], HalfSpanDays = 12, Topocentric = observer });
            timeline.Build(conjunction + 1.3);
            var frame = new ChartFrame();
            var options = new CalculationOptions(ZodiacSettings.Tropical, observer);
            double worst = 0;
            for (double jd = conjunction - 3; jd <= conjunction + 3; jd += 0.0071)
            {
                Assert.True(timeline.TryEvaluate(jd, ZodiacMode.Tropical, frame));
                BodyPosition exact = _eph.Calculate(jd, body, options);
                worst = Math.Max(worst, Math.Abs(AngleMath.Normalize180(frame.Positions[0].Longitude - exact.Longitude)) * 3600);
                worst = Math.Max(worst, Math.Abs(frame.Positions[0].Latitude - exact.Latitude) * 3600);
                worst = Math.Max(worst, Math.Abs(frame.Positions[0].Declination - exact.Declination) * 3600);
            }

            Assert.True(worst < 0.3, $"{body}{(observer is null ? "" : " topocéntrico")}: {worst:F3}\"");
        }
    }

    [Fact]
    public void Unknown_zone_is_an_error()
    {
        Assert.Throws<TimeZoneNotFoundException>(() => CivilZone.Find("Europe/Atlantis"));
        Assert.Matches("^20[0-9]{2}[a-z]$", CivilZone.DatabaseVersion);
    }
}
