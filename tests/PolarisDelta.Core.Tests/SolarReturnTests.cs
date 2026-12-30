using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Modules;
using PolarisDelta.Core.Returns;
using PolarisDelta.Core.Timeline;
using Xunit;
using Xunit.Abstractions;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// Revolución solar frente a Swiss Ephemeris C 2.10.03 (<see cref="ReturnReferenceData"/>: instante de
/// <c>swe_solcross_ut</c> y carta en él), y comportamiento de <see cref="ReturnSearch"/> y
/// <see cref="PersonalModule.SolarReturn"/>.
/// </summary>
[Collection(EphemerisCollection.Name)]
public sealed class SolarReturnTests
{
    private static readonly ZodiacSettings Lahiri = ZodiacSettings.Sidereal(Ayanamsa.Lahiri);
    private readonly EphemerisService _eph;
    private readonly ChartCalculator _calc;
    private readonly PersonalModule _personal;
    private readonly ITestOutputHelper _output;

    public SolarReturnTests(EphemerisFixture fixture, ITestOutputHelper output)
    {
        _eph = fixture.Service;
        _calc = new ChartCalculator(_eph);
        _personal = new PersonalModule(_calc);
        _output = output;
    }

    [Fact]
    public void Solar_returns_match_swiss_ephemeris_c()
    {
        double maxSeconds = 0, maxPosition = 0, maxAngle = 0, maxResidual = 0;
        foreach (var r in ReturnReferenceData.Returns)
        {
            var n = Natal(r.Name);
            Chart natal = NatalChart(r.Name, r.Sidereal);
            string what = $"{r.Name} edad {r.Age} {(r.Sidereal ? "Lahiri" : "tropical")}";

            SolarReturn here = _personal.SolarReturn(natal, r.Age);
            SolarReturn there = _personal.SolarReturn(natal, r.Age,
                new GeoLocation(n.OtherLatitude, n.OtherLongitude, n.OtherAltitude));

            double seconds = Math.Abs(here.JulianDayUt - r.JulianDayUt) * 86400.0;
            maxSeconds = Math.Max(maxSeconds, seconds);
            Assert.True(seconds < 0.05, $"{what}: instante a {seconds:F3} s del de swe_solcross_ut");
            Assert.Equal(here.JulianDayUt, there.JulianDayUt);
            Assert.Equal(r.Age, here.Age);
            Assert.False(here.IsRelocated);
            Assert.True(there.IsRelocated);
            maxResidual = Math.Max(maxResidual, here.ResidualArcsec);
            Assert.True(here.ResidualArcsec < 0.001, $"{what}: residuo {here.ResidualArcsec}\"");

            for (int i = 0; i < r.Positions.Length; i++)
            {
                Assert.True(here.Chart.TryGet((CelestialBody)i, out ChartPoint p));
                Assert.True(there.Chart.TryGet((CelestialBody)i, out ChartPoint q));
                Assert.Equal(p.Position.Longitude, q.Position.Longitude);
                maxPosition = Math.Max(maxPosition, Math.Abs(AngleMath.Normalize180(p.Position.Longitude - r.Positions[i])) * 3600);
                Arcsec.AngleEqual(r.Positions[i], p.Position.Longitude, 1, $"{what}: {(CelestialBody)i}");
            }

            HouseCusps h = Assert.NotNull(here.Chart.Houses);
            HouseCusps o = Assert.NotNull(there.Chart.Houses);
            foreach ((double expected, double actual, string name) in new[]
                     {
                         (r.Ascendant, h.Ascendant, "ASC"), (r.Midheaven, h.Midheaven, "MC"),
                         (r.OtherAscendant, o.Ascendant, "ASC relocalizado"), (r.OtherMidheaven, o.Midheaven, "MC relocalizado"),
                     })
            {
                maxAngle = Math.Max(maxAngle, Math.Abs(AngleMath.Normalize180(actual - expected)) * 3600);
                Arcsec.AngleEqual(expected, actual, 1, $"{what}: {name}");
            }
        }

        _output.WriteLine($"{ReturnReferenceData.Returns.Length} revoluciones: instante máx. {maxSeconds:F4} s, " +
                          $"posiciones máx. {maxPosition:F4}\", ángulos máx. {maxAngle:F4}\", residuo máx. {maxResidual:E2}\"");
    }

    [Fact]
    public void Lunar_returns_match_swiss_ephemeris_c()
    {
        var search = new ReturnSearch(_eph);
        double maxSeconds = 0;
        foreach (var r in ReturnReferenceData.LunarReturns)
        {
            var n = Natal(r.Name);
            double target = r.Sidereal ? n.MoonLahiri : n.MoonTropical;
            double jd = search.Find(CelestialBody.Moon, target, r.Sidereal ? Lahiri : ZodiacSettings.Tropical,
                r.NearJulianDayUt, out double residual);
            double seconds = Math.Abs(jd - r.JulianDayUt) * 86400.0;
            maxSeconds = Math.Max(maxSeconds, seconds);
            // La Luna recorre ~0,55"/s: 1 s de instante equivale a medio segundo de arco.
            Assert.True(seconds < 1.0, $"{r.Name} mes {r.Month}: instante a {seconds:F3} s del de swe_mooncross_ut");
            Assert.True(residual < 0.001, $"{r.Name} mes {r.Month}: residuo {residual}\"");
        }

        _output.WriteLine($"{ReturnReferenceData.LunarReturns.Length} revoluciones lunares: instante máx. {maxSeconds:F4} s");
    }

    /// <summary>La revolución lunar completa (<see cref="PersonalModule.LunarReturn"/>) frente a <c>swe_mooncross_ut</c>.</summary>
    [Fact]
    public void Lunar_return_charts_match_swiss_ephemeris_c()
    {
        double maxSeconds = 0;
        foreach (var r in ReturnReferenceData.LunarReturns)
        {
            Chart natal = NatalChart(r.Name, r.Sidereal);
            LunarReturn lunar = _personal.LunarReturn(natal, r.Month);
            double seconds = Math.Abs(lunar.JulianDayUt - r.JulianDayUt) * 86400.0;
            maxSeconds = Math.Max(maxSeconds, seconds);
            Assert.True(seconds < 1.0, $"{r.Name} mes {r.Month}: instante a {seconds:F3} s del de swe_mooncross_ut");
            Assert.True(lunar.ResidualArcsec < 0.001, $"{r.Name} mes {r.Month}: residuo {lunar.ResidualArcsec}\"");
            Assert.Equal(r.Month, lunar.Index);
            Assert.False(lunar.IsRelocated);
            Assert.True(natal.TryGet(CelestialBody.Moon, out ChartPoint natalMoon));
            Assert.True(lunar.Chart.TryGet(CelestialBody.Moon, out ChartPoint moon));
            // 100 ns de DateTime son 5·10⁻⁸" de Luna; el segundo intercalar no la mueve.
            Arcsec.AngleEqual(natalMoon.Position.Longitude, moon.Position.Longitude, 0.01, "Luna de la revolución");
            Assert.Equal(natal.Request.Zodiac, lunar.Chart.Request.Zodiac);

            // La revolución en curso justo antes y justo después del retorno, y a mitad de mes.
            Assert.Equal(r.Month - 1, _personal.LunarReturnIndexAt(natal, lunar.JulianDayUt - 1e-4));
            Assert.Equal(r.Month, _personal.LunarReturnIndexAt(natal, lunar.JulianDayUt + 1e-4));
            Assert.Equal(r.Month, _personal.LunarReturnIndexAt(natal, lunar.JulianDayUt + 13.0));
        }

        _output.WriteLine($"{ReturnReferenceData.LunarReturns.Length} cartas de revolución lunar: instante máx. {maxSeconds:F4} s");
    }

    [Fact]
    public void Lunar_returns_are_consecutive_and_number_zero_is_the_birth()
    {
        Chart natal = NatalChart("Madrid2001", false);
        LunarReturn birth = _personal.LunarReturn(natal, 0);
        Assert.True(Math.Abs(birth.JulianDayUt - natal.JulianDayUt) * 86400.0 < 0.01);
        Assert.Equal(0, _personal.LunarReturnIndexAt(natal, natal.JulianDayUt - 400));
        Assert.Equal(0, _personal.LunarReturnIndexAt(natal, natal.JulianDayUt + 5));

        // 400 vueltas seguidas (30 años): cada una entre 26,8 y 27,9 días después de la anterior, sin saltarse ninguna.
        double previous = birth.JulianDayUt;
        for (int n = 1; n <= 400; n++)
        {
            double jd = _personal.LunarReturn(natal, n).JulianDayUt;
            Assert.InRange(jd - previous, 26.8, 27.9);
            previous = jd;
        }
    }

    [Fact]
    public void Lunar_return_can_be_relocated_and_rejects_invalid_requests()
    {
        Chart natal = NatalChart("Sydney1996", true);
        var elsewhere = new GeoLocation(64.1355, -21.8954);
        LunarReturn home = _personal.LunarReturn(natal, 250);
        LunarReturn away = _personal.LunarReturn(natal, 250, elsewhere, HouseSystem.Koch);
        Assert.Equal(home.JulianDayUt, away.JulianDayUt);
        Assert.True(away.IsRelocated);
        Assert.Equal(HouseSystem.Koch, away.Chart.Houses!.Value.System);
        Assert.True(Math.Abs(AngleMath.Normalize180(home.Chart.Houses!.Value.Ascendant - away.Chart.Houses!.Value.Ascendant)) > 1);

        Assert.Throws<ArgumentOutOfRangeException>(() => _personal.LunarReturn(natal, -1));
        Assert.Throws<ArgumentNullException>(() => _personal.LunarReturn(null!, 1));
        Assert.Throws<ArgumentException>(() => _personal.LunarReturnIndexAt(natal, double.NaN));
        // Fuera de las efemérides (2400): error declarado.
        Assert.Throws<EphemerisException>(() => _personal.LunarReturn(natal, 6000));
    }

    [Fact]
    public void Natal_sun_of_the_application_matches_the_reference()
    {
        foreach (var n in ReturnReferenceData.Natals)
        {
            Chart tropical = NatalChart(n.Name, false);
            Assert.Equal(n.JulianDayUt, tropical.JulianDayUt, 8);
            Assert.True(tropical.TryGet(CelestialBody.Sun, out ChartPoint sun));
            Arcsec.AngleEqual(n.SunTropical, sun.Position.Longitude, 1, n.Name + ": Sol natal tropical");
            Assert.True(NatalChart(n.Name, true).TryGet(CelestialBody.Sun, out sun));
            Arcsec.AngleEqual(n.SunLahiri, sun.Position.Longitude, 1, n.Name + ": Sol natal Lahiri");
        }
    }

    [Fact]
    public void Return_number_zero_is_the_birth_itself()
    {
        Chart natal = NatalChart("Madrid2001", false);
        SolarReturn birth = _personal.SolarReturn(natal, 0);
        Assert.True(Math.Abs(birth.JulianDayUt - natal.JulianDayUt) * 86400.0 < 0.01);
        Assert.Equal(0, birth.Age);
        Arcsec.AngleEqual(natal.Houses!.Value.Ascendant, birth.Chart.Houses!.Value.Ascendant, 0.5, "ASC");
    }

    [Fact]
    public void Sun_of_the_return_chart_is_the_natal_sun()
    {
        foreach (bool sidereal in new[] { false, true })
        {
            Chart natal = NatalChart("Sydney1996", sidereal);
            Assert.True(natal.TryGet(CelestialBody.Sun, out ChartPoint natalSun));
            SolarReturn solar = _personal.SolarReturn(natal, 30);
            Assert.True(solar.Chart.TryGet(CelestialBody.Sun, out ChartPoint sun));
            Assert.Equal(natalSun.Position.Longitude, solar.NatalSunLongitude);
            // El paso por DateTime (100 ns) y el segundo intercalar no mueven al Sol ni una milésima de segundo de arco.
            Arcsec.AngleEqual(natalSun.Position.Longitude, sun.Position.Longitude, 0.001, "Sol de la revolución");
            Assert.Equal(natal.Request.Zodiac, solar.Chart.Request.Zodiac);
            Assert.Equal(natal.Request.HouseSystem, solar.Chart.Request.HouseSystem);
        }
    }

    [Fact]
    public void Sidereal_return_comes_later_by_the_precession()
    {
        const int age = 25;
        double tropical = _personal.SolarReturn(NatalChart("Madrid2001", false), age).JulianDayUt;
        double sidereal = _personal.SolarReturn(NatalChart("Madrid2001", true), age).JulianDayUt;
        // Precesión ~50,3"/año y Sol a ~1,019°/día en enero: ~19,7 min por año de edad.
        double minutesPerYear = (sidereal - tropical) * 1440.0 / age;
        Assert.InRange(minutesPerYear, 19.0, 21.0);
    }

    [Fact]
    public void House_system_can_differ_from_the_natal_one()
    {
        Chart natal = NatalChart("Quito1980", false);
        SolarReturn placidus = _personal.SolarReturn(natal, 46);
        SolarReturn whole = _personal.SolarReturn(natal, 46, houseSystem: HouseSystem.WholeSign);
        Assert.Equal(HouseSystem.WholeSign, whole.Chart.Request.HouseSystem);
        Assert.Equal(placidus.JulianDayUt, whole.JulianDayUt);
        Assert.Equal(placidus.Chart.Houses!.Value.Ascendant, whole.Chart.Houses!.Value.Ascendant, 9);
        Assert.Equal(0, whole.Chart.Houses!.Value[1] % 30, 9);
    }

    [Fact]
    public void Invalid_requests_are_rejected()
    {
        Chart natal = NatalChart("Madrid2001", false);
        Assert.Throws<ArgumentOutOfRangeException>(() => _personal.SolarReturn(natal, -1));
        Assert.Throws<ArgumentNullException>(() => _personal.SolarReturn(null!, 1));
        // 2001 + 500 queda fuera de los ficheros instalados (1200–2400): error declarado, no una posición inventada.
        Assert.Throws<EphemerisException>(() => _personal.SolarReturn(natal, 500));

        Chart noPlace = _calc.Calculate(new ChartRequest(natal.Utc));
        Assert.Throws<ArgumentException>(() => _personal.SolarReturn(noPlace, 1));
        Assert.Throws<ArgumentException>(() => _personal.SolarReturn(noPlace, 1, new GeoLocation(10, 10)));
        Assert.NotNull(_personal.SolarReturn(noPlace, 1, new GeoLocation(10, 10), HouseSystem.Koch).Chart.Houses);

        Chart noSun = _calc.Calculate(new ChartRequest(natal.Utc) { Bodies = [CelestialBody.Moon], AspectBodies = [] });
        Assert.Throws<ArgumentException>(() => _personal.SolarReturn(noSun, 1, new GeoLocation(10, 10), HouseSystem.Koch));
        Chart topocentric = _calc.Calculate(new ChartRequest(natal.Utc)
        {
            Location = natal.Request.Location, HouseSystem = HouseSystem.Placidus, Topocentric = true,
        });
        Assert.Throws<ArgumentException>(() => _personal.SolarReturn(topocentric, 1));

        var search = new ReturnSearch(_eph);
        Assert.Throws<ArgumentException>(() => search.Find(CelestialBody.Mars, 10, ZodiacSettings.Tropical, 2451545, out _));
        Assert.Throws<ArgumentException>(() => search.Find(CelestialBody.Sun, double.NaN, ZodiacSettings.Tropical, 2451545, out _));
        Assert.Throws<ArgumentException>(() => search.Find(CelestialBody.Sun, 10, ZodiacSettings.Tropical, double.PositiveInfinity, out _));
        Assert.Throws<ArgumentNullException>(() => new ReturnSearch(null!));
    }

    [Fact]
    public void Search_finds_the_nearest_crossing_from_either_side()
    {
        var search = new ReturnSearch(_eph);
        double expected = search.Find(CelestialBody.Sun, 100, ZodiacSettings.Tropical, 2461224, out _); // julio de 2026
        foreach (double offset in new[] { -170.0, -60, -1, 1, 60, 170 })
        {
            double jd = search.Find(CelestialBody.Sun, 100, ZodiacSettings.Tropical, expected + offset, out double residual);
            Assert.True(Math.Abs(jd - expected) * 86400 < 0.001, $"desde {offset} días: {(jd - expected) * 86400} s");
            Assert.True(residual < 0.001);
        }

        // Longitudes fuera de [0, 360) valen igual.
        Assert.Equal(expected, search.Find(CelestialBody.Sun, 460, ZodiacSettings.Tropical, 2461224, out _), 8);
        Assert.Equal(expected, search.Find(CelestialBody.Sun, -260, ZodiacSettings.Tropical, 2461224, out _), 8);
    }

    [Fact]
    public void Return_just_after_the_1800_file_switch_does_not_depend_on_where_the_search_starts()
    {
        // Encontrado con tools/DiffFuzz (semilla 3): swe_solcross_ut, al empezar en sepl_12 y terminar en sepl_18, deja los dos
        // ficheros leídos y se va 0,07 s. Referencia: Newton sobre swe_calc_ut con la biblioteca recién abierta (2.10.03).
        const double expected = 2378535.501687988; // 1800-02-09
        const double target = 296.0243263470383;
        ZodiacSettings zodiac = ZodiacSettings.Sidereal(Ayanamsa.GalacticCenter0Sag);
        var search = new ReturnSearch(_eph);
        foreach (double near in new[] { expected + 0.3, 2378490.0, 2378496.4, 2378700.0 })
        {
            // Antes de cada búsqueda, una posición en el otro bloque de 600 años.
            _eph.Calculate(2336000.5, CelestialBody.Sun, CalculationOptions.Geocentric(zodiac));
            double jd = search.Find(CelestialBody.Sun, target, zodiac, near, out double residual);
            Assert.True(Math.Abs(jd - expected) * 86400 < 0.01, $"desde JD {near}: {(jd - expected) * 86400} s");
            Assert.True(residual < 0.001);
        }
    }

    [Fact]
    public void Julian_day_to_utc_is_the_inverse_of_utc_to_julian_day()
    {
        var random = new Random(20261230);
        for (int i = 0; i < 2000; i++)
        {
            // 1201–2399, con y sin segundos intercalares (desde 1972).
            double jd = 2159716.5 + random.NextDouble() * (2597275.5 - 2159716.5);
            DateTime utc = _eph.JulianDayUtToUtc(jd);
            Assert.Equal(DateTimeKind.Utc, utc.Kind);
            double back = _eph.UtcToJulianDayUt(utc);
            // Un double de JD resuelve ~40 µs; DateTime, 0,1 µs.
            Assert.True(Math.Abs(back - jd) * 86400 < 1e-4, $"JD {jd:R}: ida y vuelta a {(back - jd) * 86400} s");
        }

        Assert.Equal(new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc),
            _eph.JulianDayUtToUtc(_eph.UtcToJulianDayUt(new DateTime(2000, 1, 1, 12, 0, 0, DateTimeKind.Utc))), TimeSpan.FromMilliseconds(0.1));
        Assert.Throws<ArgumentException>(() => _eph.JulianDayUtToUtc(double.NaN));
        Assert.Throws<EphemerisException>(() => _eph.JulianDayUtToUtc(-1e7));
    }

    [Fact]
    public void Frame_over_natal_takes_natal_houses_and_cross_aspects_without_allocating()
    {
        Chart natal = NatalChart("Madrid2001", false);
        Chart solar = _personal.SolarReturn(natal, 26).Chart;
        var natalFrame = new ChartFrame();
        natalFrame.CopyFrom(natal);
        var frame = new ChartFrame();
        frame.CopyOver(solar, natalFrame); // calentamiento (JIT)

        long before = GC.GetAllocatedBytesForCurrentThread();
        frame.CopyOver(solar, natalFrame);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

        Assert.False(frame.HasHouses);
        Assert.Equal(solar.JulianDayUt, frame.JulianDayUt);
        Assert.Equal(solar.Points.Length, frame.Count);
        Assert.Equal(0, frame.FixedStarCount);
        HouseCusps houses = natal.Houses!.Value;
        for (int i = 0; i < frame.Count; i++)
        {
            Assert.Equal(solar.Points[i].Position.Longitude, frame.Positions[i].Longitude);
            Assert.Equal(houses.HouseOf(frame.Positions[i].Longitude), frame.HouseOfBody[i]);
        }

        Aspect[] expected = ChartCalculator.CrossAspects(solar, natal);
        Assert.Equal(expected.Length, frame.AspectCount);
        Assert.NotEmpty(expected);
        for (int i = 0; i < expected.Length; i++)
        {
            Assert.Equal(expected[i].First, frame.Aspects[i].First);
            Assert.Equal(expected[i].Second, frame.Aspects[i].Second);
            Assert.Equal(expected[i].Type, frame.Aspects[i].Type);
            Assert.Equal(expected[i].Orb, frame.Aspects[i].Orb, 12);
        }

        // El Sol de la revolución está en conjunción exacta con el natal.
        Assert.Contains(expected, a => a.First == CelestialBody.Sun && a.Second == CelestialBody.Sun &&
                                       a.Type == AspectType.Conjunction && a.Orb < 1e-6);
    }

    private static (string Name, int Year, int Month, int Day, int Hour, int Minute, int Second, double JulianDayUt,
        double SunTropical, double SunLahiri, double MoonTropical, double MoonLahiri, double Latitude, double Longitude,
        double Altitude, double OtherLatitude, double OtherLongitude, double OtherAltitude) Natal(string name) =>
        Array.Find(ReturnReferenceData.Natals, n => n.Name == name);

    private Chart NatalChart(string name, bool sidereal)
    {
        var n = Natal(name);
        return _calc.Calculate(new ChartRequest(new DateTime(n.Year, n.Month, n.Day, n.Hour, n.Minute, n.Second, DateTimeKind.Utc))
        {
            Zodiac = sidereal ? Lahiri : ZodiacSettings.Tropical,
            Location = new GeoLocation(n.Latitude, n.Longitude, n.Altitude),
            HouseSystem = HouseSystem.Placidus,
        });
    }
}
