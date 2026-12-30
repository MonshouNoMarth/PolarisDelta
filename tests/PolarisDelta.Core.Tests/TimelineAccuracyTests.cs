using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Timeline;
using Xunit;
using Xunit.Abstractions;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// La interpolación del precálculo frente al cálculo directo con Swiss Ephemeris, en instantes pseudoaleatorios
/// de la ventana (no coincidentes con las muestras). Tolerancias: 0,5" en posiciones y cúspides; 1"/día en
/// velocidades.
/// </summary>
/// <remarks>
/// <para>Velocidad topocéntrica: Swiss Ephemeris la aproxima y difiere hasta ~20"/día de la derivada real de sus
/// propias posiciones topocéntricas (medido con diferencias centrales). Como referencia se usa esa derivada.</para>
/// <para>Lilith osculadora: la serie de Swiss Ephemeris tiene cambios bruscos de pendiente (el error no baja al
/// reducir el paso), así que su velocidad se compara con 60"/día (0,017°/día sobre velocidades de varios °/día).
/// La posición sí cumple 0,5".</para>
/// </remarks>
/// </summary>
[Collection(EphemerisCollection.Name)]
public sealed class TimelineAccuracyTests
{
    private const double PositionTolerance = 0.5;
    private const double HouseTolerance = 0.5;
    private const int Samples = 400;

    private static readonly CelestialBody[] Bodies =
    [
        CelestialBody.Sun, CelestialBody.Moon, CelestialBody.Mercury, CelestialBody.Venus, CelestialBody.Mars,
        CelestialBody.Jupiter, CelestialBody.Saturn, CelestialBody.Uranus, CelestialBody.Neptune, CelestialBody.Pluto,
        CelestialBody.TrueNode, CelestialBody.MeanNode, CelestialBody.MeanLilith, CelestialBody.TrueLilith,
        CelestialBody.Eris,
    ];

    private readonly EphemerisService _eph;
    private readonly ITestOutputHelper _output;

    public TimelineAccuracyTests(EphemerisFixture fixture, ITestOutputHelper output)
    {
        _eph = fixture.Service;
        _output = output;
    }

    public static TheoryData<int, int, int, bool, int> Positions => new()
    {
        // año, mes, día, topocéntrico, ayanamsa (-1 = tropical)
        { 2026, 12, 10, false, -1 },
        { 2026, 12, 10, false, (int)Ayanamsa.Lahiri },
        { 1850, 3, 1, false, (int)Ayanamsa.FaganBradley },
        { 2350, 7, 15, false, -1 },
        { 2026, 12, 10, true, -1 },
        { 2003, 8, 27, true, (int)Ayanamsa.Lahiri }, // oposición cercana de Marte (máximo paralaje)
        { 1650, 3, 1, false, (int)Ayanamsa.Lahiri }, // sepl_12
        { 1800, 1, 10, false, -1 }, // la ventana cruza el cambio de sepl_12 a sepl_18
    };

    [Theory]
    [MemberData(nameof(Positions))]
    public void Interpolated_positions_match_swiss_ephemeris(int year, int month, int day, bool topocentric,
        int ayanamsa)
    {
        GeoLocation madrid = new(40.4168, -3.7038, 650);
        var zodiac = ayanamsa < 0 ? ZodiacSettings.Tropical : ZodiacSettings.Sidereal((Ayanamsa)ayanamsa);
        var options = new SkyTimelineOptions
        {
            Bodies = Bodies,
            Topocentric = topocentric ? madrid : null,
            Ayanamsa = zodiac.Ayanamsa,
            HalfSpanDays = topocentric ? 10 : 45,
        };
        var timeline = new SkyTimeline(_eph, options);
        double center = _eph.JulianDay(year, month, day, 0);
        timeline.Build(center);
        Assert.Empty(timeline.Unavailable);

        var frame = new ChartFrame();
        var direct = new CalculationOptions(zodiac, topocentric ? madrid : null);
        var maxLon = new double[Bodies.Length];
        var maxOther = new double[Bodies.Length];
        var maxSpeed = new double[Bodies.Length];
        var random = new Random(year * 100 + month);
        for (int n = 0; n < Samples; n++)
        {
            double jd = timeline.StartJd + random.NextDouble() * (timeline.EndJd - timeline.StartJd);
            Assert.True(timeline.TryEvaluate(jd, zodiac.Mode, frame));
            Assert.Equal(Bodies.Length, frame.Count);
            for (int i = 0; i < Bodies.Length; i++)
            {
                BodyPosition interpolated = frame.Positions[i];
                BodyPosition expected = _eph.Calculate(jd, Bodies[i], direct);
                maxLon[i] = Math.Max(maxLon[i],
                    Math.Abs(AngleMath.Normalize180(interpolated.Longitude - expected.Longitude)) * 3600);
                maxOther[i] = Math.Max(maxOther[i], Math.Max(
                    Math.Abs(interpolated.Latitude - expected.Latitude),
                    Math.Abs(interpolated.Declination - expected.Declination)) * 3600);
                double referenceSpeed = topocentric ? NumericSpeed(jd, Bodies[i], direct) : expected.LongitudeSpeed;
                maxSpeed[i] = Math.Max(maxSpeed[i],
                    Math.Abs(interpolated.LongitudeSpeed - referenceSpeed) * 3600);
            }
        }

        for (int i = 0; i < Bodies.Length; i++)
        {
            _output.WriteLine($"{Bodies[i],-11} lon {maxLon[i]:F4}\"  lat/dec {maxOther[i]:F4}\"  vel {maxSpeed[i]:F4}\"/d");
            // Plutón salta 0,63" entre sepl_12 y sepl_18 el 1800-01-01 (igual en Swiss Ephemeris C 2.10.03): el
            // interpolador no puede seguir un salto de la propia efeméride.
            double lonTolerance = year == 1800 && Bodies[i] == CelestialBody.Pluto ? 1.0 : PositionTolerance;
            Assert.True(maxLon[i] <= lonTolerance, $"{Bodies[i]} longitud {maxLon[i]:F4}\"");
            Assert.True(maxOther[i] <= PositionTolerance, $"{Bodies[i]} latitud/declinación {maxOther[i]:F4}\"");
            Assert.True(maxSpeed[i] <= (Bodies[i] == CelestialBody.TrueLilith ? 60.0 : 1.0), $"{Bodies[i]} velocidad {maxSpeed[i]:F4}\"/día");
        }
    }

    private double NumericSpeed(double jd, CelestialBody body, in CalculationOptions options)
    {
        const double h = 1e-3;
        double after = _eph.Calculate(jd + h, body, options).Longitude;
        double before = _eph.Calculate(jd - h, body, options).Longitude;
        return AngleMath.Normalize180(after - before) / (2 * h);
    }

    public static TheoryData<double, double, int, int> HouseCases()
    {
        var data = new TheoryData<double, double, int, int>();
        double[][] places = [[40.4168, -3.7038], [-34.6037, -58.3816], [59.9139, 10.7522]];
        foreach (double[] place in places)
        {
            foreach (HouseSystem system in Enum.GetValues<HouseSystem>())
            {
                data.Add(place[0], place[1], (int)system, -1);
                data.Add(place[0], place[1], (int)system, (int)Ayanamsa.Lahiri);
            }
        }

        return data;
    }

    [Theory]
    [MemberData(nameof(HouseCases))]
    public void Interpolated_houses_match_swiss_ephemeris(double latitude, double longitude, int system, int ayanamsa)
    {
        var location = new GeoLocation(latitude, longitude);
        var zodiac = ayanamsa < 0 ? ZodiacSettings.Tropical : ZodiacSettings.Sidereal((Ayanamsa)ayanamsa);
        var options = new SkyTimelineOptions
        {
            Bodies = [CelestialBody.Sun],
            HouseLocation = location,
            HouseSystem = (HouseSystem)system,
            Ayanamsa = zodiac.Ayanamsa,
            HalfSpanDays = 2,
        };
        var timeline = new SkyTimeline(_eph, options);
        timeline.Build(_eph.JulianDay(2026, 6, 21, 12));

        var frame = new ChartFrame();
        var random = new Random(system * 7 + ayanamsa);
        double max = 0;
        int compared = 0;
        for (int n = 0; n < Samples; n++)
        {
            double jd = timeline.StartJd + random.NextDouble() * (timeline.EndJd - timeline.StartJd);
            Assert.True(timeline.TryEvaluate(jd, zodiac.Mode, frame));
            HouseCusps expected;
            try
            {
                expected = _eph.CalculateHouses(jd, location, (HouseSystem)system, zodiac);
            }
            catch (EphemerisException)
            {
                Assert.False(frame.HasHouses);
                continue;
            }

            if (!frame.HasHouses) continue; // vecino inválido junto a una zona sin solución
            compared++;
            HouseCusps actual = frame.Houses;
            for (int c = 1; c <= 12; c++)
                max = Math.Max(max, Math.Abs(AngleMath.Normalize180(actual[c] - expected[c])) * 3600);
            max = Math.Max(max, Math.Abs(AngleMath.Normalize180(actual.Ascendant - expected.Ascendant)) * 3600);
            max = Math.Max(max, Math.Abs(AngleMath.Normalize180(actual.Midheaven - expected.Midheaven)) * 3600);
            max = Math.Max(max, Math.Abs(AngleMath.Normalize180(actual.Vertex - expected.Vertex)) * 3600);
        }

        _output.WriteLine($"{(HouseSystem)system} {latitude:F1}° {(ayanamsa < 0 ? "trop" : "sid")}: max {max:F4}\" ({compared} comparadas)");
        Assert.True(compared > Samples / 2, $"Solo {compared} instantes comparables");
        Assert.True(max <= HouseTolerance, $"{(HouseSystem)system}: {max:F4}\"");
    }
}
