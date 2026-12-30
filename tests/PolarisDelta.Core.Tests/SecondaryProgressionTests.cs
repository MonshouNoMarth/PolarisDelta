using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Modules;
using PolarisDelta.Core.Progressions;
using PolarisDelta.Core.Timeline;
using Xunit;
using Xunit.Abstractions;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// Progresiones secundarias frente a Swiss Ephemeris C 2.10.03 (<see cref="ProgressionReferenceData"/>: posiciones del día
/// progresado y casas de <c>swe_houses_armc</c> desde el MC por arco solar), y el camino sin asignaciones del bucle por frame.
/// </summary>
[Collection(EphemerisCollection.Name)]
public sealed class SecondaryProgressionTests
{
    private static readonly ZodiacSettings Lahiri = ZodiacSettings.Sidereal(Ayanamsa.Lahiri);
    private readonly EphemerisService _eph;
    private readonly ChartCalculator _calc;
    private readonly PersonalModule _personal;
    private readonly ITestOutputHelper _output;

    public SecondaryProgressionTests(EphemerisFixture fixture, ITestOutputHelper output)
    {
        _eph = fixture.Service;
        _calc = new ChartCalculator(_eph);
        _personal = new PersonalModule(_calc);
        _output = output;
    }

    [Fact]
    public void Progressed_charts_match_swiss_ephemeris_c()
    {
        double maxPosition = 0, maxAngle = 0, maxCusp = 0, maxDay = 0, maxObliquity = 0;
        foreach (var r in ProgressionReferenceData.Rows)
        {
            HouseSystem system = Enum.Parse<HouseSystem>(r.System);
            SecondaryProgressions progressions = _personal.Progressions(NatalChart(r.Name, r.Sidereal, system));
            ProgressedChart p = progressions.Calculate(r.TargetJulianDayUt);
            string what = $"{r.Name} {r.Age} años {(r.Sidereal ? "Lahiri" : "tropical")} {r.System}";

            double seconds = Math.Abs(p.ProgressedJulianDayUt - r.ProgressedJulianDayUt) * 86400;
            maxDay = Math.Max(maxDay, seconds);
            Assert.True(seconds < 0.01, $"{what}: día progresado a {seconds} s");
            Assert.Equal(r.TargetJulianDayUt, p.TargetJulianDayUt);
            Assert.Null(p.Chart.Houses);
            maxObliquity = Math.Max(maxObliquity, Math.Abs(p.Obliquity - r.Obliquity) * 3600);
            Assert.True(Math.Abs(p.Obliquity - r.Obliquity) * 3600 < 0.01, $"{what}: oblicuidad");

            for (int i = 0; i < r.Positions.Length; i++)
            {
                Assert.True(p.Chart.TryGet((CelestialBody)i, out ChartPoint point));
                maxPosition = Math.Max(maxPosition, Diff(point.Position.Longitude, r.Positions[i]));
                Arcsec.AngleEqual(r.Positions[i], point.Position.Longitude, 1, $"{what}: {(CelestialBody)i}");
            }

            maxAngle = Math.Max(maxAngle, Math.Max(Diff(p.Houses.Midheaven, r.Midheaven), Diff(p.Houses.Ascendant, r.Ascendant)));
            Arcsec.AngleEqual(r.Midheaven, p.Houses.Midheaven, 1, what + ": MC");
            Arcsec.AngleEqual(r.Ascendant, p.Houses.Ascendant, 1, what + ": ASC");
            Assert.Equal(system, p.Houses.System);
            for (int house = 1; house <= 12; house++)
            {
                maxCusp = Math.Max(maxCusp, Diff(p.Houses[house], r.Cusps[house - 1]));
                Arcsec.AngleEqual(r.Cusps[house - 1], p.Houses[house], 1, $"{what}: cúspide {house}");
            }
        }

        _output.WriteLine($"{ProgressionReferenceData.Rows.Length} progresiones: posiciones máx. {maxPosition:F4}\", ASC/MC máx. " +
                          $"{maxAngle:F4}\", cúspides máx. {maxCusp:F4}\", día progresado máx. {maxDay:E2} s, oblicuidad máx. {maxObliquity:E2}\"");
    }

    [Fact]
    public void Frame_angles_match_the_exact_calculation_without_allocating()
    {
        double max = 0;
        var frame = new ChartFrame();
        foreach (bool sidereal in new[] { false, true })
        foreach (string name in new[] { "Madrid2001", "Sydney1996", "Quito1980", "Paris1650" })
        {
            Chart natal = NatalChart(name, sidereal, HouseSystem.Placidus);
            SecondaryProgressions progressions = _personal.Progressions(natal);
            var options = new SkyTimelineOptions { Ayanamsa = Ayanamsa.Lahiri, HalfSpanDays = 90 };
            var timeline = new SkyTimeline(_eph, options);
            timeline.Build(natal.JulianDayUt + 80);
            ZodiacMode mode = sidereal ? ZodiacMode.Sidereal : ZodiacMode.Tropical;
            foreach (double age in new[] { -3.5, 0, 0.01, 7.3, 33.33, 64.9, 99.2, 159.0 })
            {
                double target = natal.JulianDayUt + age * SecondaryProgressions.TropicalYear;
                ProgressedChart exact = progressions.Calculate(target);
                double day = progressions.ProgressedJulianDay(target);
                Assert.Equal(natal.JulianDayUt + age, day, 9);
                Assert.Equal(target, progressions.TargetJulianDay(day), 4);
                Assert.True(timeline.TryEvaluate(day, mode, frame));
                Assert.False(frame.HasProgressedAngles);

                long before = GC.GetAllocatedBytesForCurrentThread();
                bool ok = progressions.TryApplyAngles(frame);
                long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
                Assert.True(ok);
                if (age != -3.5) Assert.Equal(0, allocated); // la primera llamada compila el método
                Assert.True(frame.HasProgressedAngles);
                Assert.False(frame.HasHouses);
                max = Math.Max(max, Math.Max(Diff(frame.ProgressedMidheaven, exact.Houses.Midheaven),
                    Diff(frame.ProgressedAscendant, exact.Houses.Ascendant)));
                // Interpolación del Sol (≤ 0,1") más la de la oblicuidad (< 0,01").
                Arcsec.AngleEqual(exact.Houses.Midheaven, frame.ProgressedMidheaven, 0.3, $"{name} {age}: MC");
                Arcsec.AngleEqual(exact.Houses.Ascendant, frame.ProgressedAscendant, 0.3, $"{name} {age}: ASC");
            }

            // El siguiente relleno del frame borra los ángulos progresados.
            Assert.True(timeline.TryEvaluate(natal.JulianDayUt + 10, mode, frame));
            Assert.False(frame.HasProgressedAngles);
        }

        _output.WriteLine($"Ángulos del frame frente al cálculo exacto: máx. {max:F4}\"");
    }

    /// <summary>Dentro de los círculos polares Swiss Ephemeris elige el ascendente al este del meridiano y, en Regiomontano,
    /// Campano y Topocéntrico, lleva el medio cielo con él: el bucle por frame da los mismos ángulos que la carta exacta.</summary>
    [Fact]
    public void Frame_angles_follow_swiss_ephemeris_inside_the_polar_circles()
    {
        var frame = new ChartFrame();
        int swapped = 0, compared = 0;
        foreach (double latitude in new[] { 67.5, 78.2, -71.0, -89.0 })
        foreach (HouseSystem system in new[] { HouseSystem.Equal, HouseSystem.Porphyry, HouseSystem.Regiomontanus, HouseSystem.Campanus,
                     HouseSystem.Topocentric, HouseSystem.WholeSign })
        foreach (int hour in new[] { 1, 7, 13, 19 })
        {
            Chart natal = _calc.Calculate(new ChartRequest(new DateTime(1987, 3, 9, hour, 20, 0, DateTimeKind.Utc))
            {
                Location = new GeoLocation(latitude, 25), HouseSystem = system,
            });
            SecondaryProgressions progressions = _personal.Progressions(natal);
            var timeline = new SkyTimeline(_eph, new SkyTimelineOptions { HalfSpanDays = 60 });
            timeline.Build(natal.JulianDayUt + 50);
            foreach (double age in new[] { 0.0, 21.4, 48.7, 77.7, 105.2 })
            {
                double target = natal.JulianDayUt + age * SecondaryProgressions.TropicalYear;
                ProgressedChart exact = progressions.Calculate(target);
                Assert.True(timeline.TryEvaluate(progressions.ProgressedJulianDay(target), ZodiacMode.Tropical, frame));
                Assert.True(progressions.TryApplyAngles(frame));
                Arcsec.AngleEqual(exact.Houses.Midheaven, frame.ProgressedMidheaven, 0.3, $"{latitude} {system} {hour} h, {age}: MC");
                // Junto al polo el ascendente recorre el zodiaco muy deprisa: el 0,1" del Sol interpolado se multiplica.
                Arcsec.AngleEqual(exact.Houses.Ascendant, frame.ProgressedAscendant, Math.Abs(latitude) > 80 ? 30 : 3,
                    $"{latitude} {system} {hour} h, {age}: ASC");
                compared++;
                double culminating = SecondaryProgressions.MidheavenOf(exact.Houses.Armc, exact.Obliquity);
                if (Diff(culminating, exact.Houses.Midheaven) > 3600) swapped++;
            }
        }

        _output.WriteLine($"{compared} comparaciones; en {swapped} Swiss Ephemeris da el medio cielo opuesto al que culmina");
        Assert.True(swapped > 10);
    }

    [Fact]
    public void Interpolated_obliquity_follows_swiss_ephemeris()
    {
        Chart natal = NatalChart("Madrid2001", false, HouseSystem.Placidus);
        SecondaryProgressions progressions = _personal.Progressions(natal);
        var random = new Random(7);
        double max = 0;
        for (int i = 0; i < 500; i++)
        {
            double jd = natal.JulianDayUt + SecondaryProgressions.MinAgeYears +
                        random.NextDouble() * (SecondaryProgressions.MaxAgeYears - SecondaryProgressions.MinAgeYears);
            Assert.True(progressions.TryObliquity(jd, out double obliquity));
            max = Math.Max(max, Math.Abs(obliquity - _eph.TrueObliquity(jd)) * 3600);
        }

        Assert.True(max < 0.01, $"oblicuidad interpolada a {max}\"");
        Assert.False(progressions.TryObliquity(natal.JulianDayUt + SecondaryProgressions.MaxAgeYears + 5, out _));
        Assert.False(progressions.TryObliquity(natal.JulianDayUt + SecondaryProgressions.MinAgeYears - 5, out _));
        Assert.False(progressions.TryObliquity(double.NaN, out _));
        _output.WriteLine($"Oblicuidad interpolada: máx. {max:E2}\"");
    }

    [Fact]
    public void At_birth_the_progressed_chart_is_the_natal_chart()
    {
        foreach (HouseSystem system in Enum.GetValues<HouseSystem>())
        foreach (bool sidereal in new[] { false, true })
        {
            Chart natal = NatalChart("Sydney1996", sidereal, system);
            ProgressedChart p = _personal.Progressions(natal).Calculate(natal.JulianDayUt);
            HouseCusps n = natal.Houses!.Value;
            Assert.Equal(0, p.SolarArc, 6);
            // Las casas desde el ARMC reproducen las de swe_houses_ex en el instante natal.
            Arcsec.AngleEqual(n.Midheaven, p.Houses.Midheaven, 0.01, $"{system}: MC");
            Arcsec.AngleEqual(n.Ascendant, p.Houses.Ascendant, 0.01, $"{system}: ASC");
            Arcsec.AngleEqual(n.Vertex, p.Houses.Vertex, 0.01, $"{system}: vértice");
            for (int house = 1; house <= 12; house++)
                Arcsec.AngleEqual(n[house], p.Houses[house], 0.01, $"{system} {(sidereal ? "Lahiri" : "tropical")}: cúspide {house}");
        }
    }

    [Fact]
    public void Midheaven_advances_by_the_solar_arc_and_the_sun_by_a_degree_a_year()
    {
        Chart natal = NatalChart("Madrid2001", false, HouseSystem.Placidus);
        SecondaryProgressions progressions = _personal.Progressions(natal);
        ProgressedChart p = progressions.Calculate(natal.JulianDayUt + 30 * SecondaryProgressions.TropicalYear);
        Assert.InRange(p.SolarArc, 29.5, 31.5); // enero: el Sol va a ~1,019°/día
        Arcsec.AngleEqual(natal.Houses!.Value.Midheaven + p.SolarArc, p.Houses.Midheaven, 0.001, "MC");
        Assert.Equal(natal.JulianDayUt + 30, p.ProgressedJulianDayUt, 8);
        ProgressedChart converse = progressions.Calculate(natal.JulianDayUt - 2 * SecondaryProgressions.TropicalYear);
        Assert.InRange(converse.SolarArc, -2.1, -1.9);
    }

    [Fact]
    public void Houses_from_armc_validate_their_input_and_report_polar_failures()
    {
        Assert.Throws<ArgumentException>(() => _eph.CalculateHousesFromArmc(double.NaN, 40, 23.4, HouseSystem.Placidus));
        Assert.Throws<ArgumentException>(() => _eph.CalculateHousesFromArmc(10, 91, 23.4, HouseSystem.Placidus));
        Assert.Throws<ArgumentException>(() => _eph.CalculateHousesFromArmc(10, 40, double.PositiveInfinity, HouseSystem.Placidus));
        Assert.Throws<EphemerisException>(() => _eph.CalculateHousesFromArmc(10, 80, 23.4, HouseSystem.Koch));
        Assert.Throws<ArgumentException>(() => _eph.TrueObliquity(double.NaN));
        Assert.InRange(_eph.TrueObliquity(2451545.0), 23.43, 23.45);
        HouseCusps whole = _eph.CalculateHousesFromArmc(370, 40, 23.44, HouseSystem.WholeSign, 24.1);
        Assert.Equal(0, whole[1] % 30, 9);
        Assert.Equal(10, whole.Armc, 9);
    }

    [Fact]
    public void Invalid_natal_charts_are_rejected()
    {
        Chart natal = NatalChart("Madrid2001", false, HouseSystem.Placidus);
        Assert.Throws<ArgumentNullException>(() => _personal.Progressions(null!));
        Assert.Throws<ArgumentException>(() => _personal.Progressions(_calc.Calculate(new ChartRequest(natal.Utc))));
        Assert.Throws<ArgumentException>(() => _personal.Progressions(_calc.Calculate(new ChartRequest(natal.Utc)
        {
            Location = natal.Request.Location, HouseSystem = HouseSystem.Placidus, Topocentric = true,
        })));
        Assert.Throws<ArgumentException>(() => _personal.Progressions(_calc.Calculate(new ChartRequest(natal.Utc)
        {
            Location = natal.Request.Location, HouseSystem = HouseSystem.Placidus, Bodies = [CelestialBody.Moon], AspectBodies = [],
        })));
        Assert.Throws<ArgumentException>(() => _personal.Progressions(natal).Calculate(double.NaN));
        var frame = new ChartFrame();
        Assert.False(_personal.Progressions(natal).TryApplyAngles(frame)); // sin Sol
        Assert.False(frame.HasProgressedAngles);
    }

    private static double Diff(double a, double b) => Math.Abs(AngleMath.Normalize180(a - b)) * 3600;

    private Chart NatalChart(string name, bool sidereal, HouseSystem system)
    {
        var n = Array.Find(ReturnReferenceData.Natals, x => x.Name == name);
        return _calc.Calculate(new ChartRequest(new DateTime(n.Year, n.Month, n.Day, n.Hour, n.Minute, n.Second, DateTimeKind.Utc))
        {
            Zodiac = sidereal ? Lahiri : ZodiacSettings.Tropical,
            Location = new GeoLocation(n.Latitude, n.Longitude, n.Altitude),
            HouseSystem = system,
        });
    }
}
