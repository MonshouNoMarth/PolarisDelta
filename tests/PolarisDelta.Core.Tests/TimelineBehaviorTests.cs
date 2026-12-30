using System;
using System.Threading;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Modules;
using PolarisDelta.Core.Timeline;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>Comportamiento del precálculo: ventanas, doble búfer, casas/aspectos del frame y Zero-GC.</summary>
[Collection(EphemerisCollection.Name)]
public sealed class TimelineBehaviorTests
{
    private static readonly GeoLocation Madrid = new(40.4168, -3.7038, 650);
    private readonly EphemerisService _eph;

    public TimelineBehaviorTests(EphemerisFixture fixture)
    {
        _eph = fixture.Service;
    }

    [Fact]
    public void Evaluate_outside_window_returns_false()
    {
        var timeline = new SkyTimeline(_eph, new SkyTimelineOptions { HalfSpanDays = 5 });
        double center = _eph.JulianDay(2026, 12, 10, 0);
        var frame = new ChartFrame();
        Assert.False(timeline.TryEvaluate(center, ZodiacMode.Tropical, frame));
        timeline.Build(center);
        Assert.True(timeline.TryEvaluate(center + 4.9, ZodiacMode.Tropical, frame));
        Assert.False(timeline.TryEvaluate(center + 5.1, ZodiacMode.Tropical, frame));
        Assert.False(timeline.TryEvaluate(center - 5.1, ZodiacMode.Tropical, frame));
    }

    [Fact]
    public void Frame_matches_chart_calculator_houses_and_aspects()
    {
        double jd = _eph.JulianDay(2026, 12, 10, 18.25);
        var utc = new DateTime(2026, 12, 10, 18, 15, 0, DateTimeKind.Utc);
        var zodiac = ZodiacSettings.Sidereal(Ayanamsa.Lahiri);
        Chart chart = new PlaceModule(new ChartCalculator(_eph)).Country(utc, Madrid, HouseSystem.Koch, zodiac);

        var timeline = new SkyTimeline(_eph, new SkyTimelineOptions
        {
            HouseLocation = Madrid,
            HouseSystem = HouseSystem.Koch,
            Ayanamsa = Ayanamsa.Lahiri,
            HalfSpanDays = 1,
        });
        timeline.Build(jd);
        var frame = new ChartFrame();
        Assert.True(timeline.TryEvaluate(chart.JulianDayUt, ZodiacMode.Sidereal, frame));

        Assert.True(frame.HasHouses);
        Assert.Equal(zodiac, frame.Zodiac);
        Arcsec.AngleEqual(chart.Houses!.Value.Ascendant, frame.Houses.Ascendant, 0.5, "ASC");
        for (int i = 0; i < frame.Count; i++)
        {
            Assert.True(chart.TryGet(frame.Positions[i].Body, out ChartPoint point));
            Arcsec.AngleEqual(point.Position.Longitude, frame.Positions[i].Longitude, 0.5, point.Position.Body.ToString());
            Assert.Equal(point.House, frame.HouseOfBody[i]);
        }

        // Mismos aspectos (mismo par, tipo y orbe) que el cálculo directo, ordenados por orbe.
        Assert.Equal(chart.Aspects.Length, frame.AspectCount);
        for (int i = 0; i < frame.AspectCount; i++)
        {
            Aspect expected = chart.Aspects[i];
            Aspect actual = frame.Aspects[i];
            Assert.Equal(expected.Type, actual.Type);
            Assert.Equal(expected.First, actual.First);
            Assert.Equal(expected.Second, actual.Second);
            Arcsec.ValueEqual(expected.Orb, actual.Orb, 1.0, "orbe");
            Assert.Equal(expected.IsApplying, actual.IsApplying);
            if (i > 0) Assert.True(frame.Aspects[i - 1].Orb <= actual.Orb);
        }
    }

    [Fact]
    public void Transit_frame_uses_natal_houses_and_cross_aspects()
    {
        var birth = new BirthData(new DateTime(2001, 1, 1, 21, 0, 0), "Europe/Madrid", Madrid);
        var personal = new PersonalModule(new ChartCalculator(_eph));
        Chart natalChart = personal.Natal(birth, HouseSystem.Placidus, ZodiacSettings.Tropical);
        var utc = new DateTime(2026, 12, 10, 12, 0, 0, DateTimeKind.Utc);
        Transits expected = personal.Transits(natalChart, utc);

        var natal = new ChartFrame();
        natal.CopyFrom(natalChart);
        var timeline = new SkyTimeline(_eph, new SkyTimelineOptions { HalfSpanDays = 1 });
        timeline.Build(expected.Sky.JulianDayUt);
        var frame = new ChartFrame();
        Assert.True(timeline.TryEvaluate(expected.Sky.JulianDayUt, ZodiacMode.Tropical, frame, natal));

        Assert.False(frame.HasHouses);
        for (int i = 0; i < frame.Count; i++)
        {
            ChartPoint p = Array.Find(expected.PointsInNatalHouses, x => x.Position.Body == frame.Positions[i].Body);
            Assert.Equal(p.House, frame.HouseOfBody[i]);
        }

        Assert.Equal(expected.AspectsToNatal.Length, frame.AspectCount);
        for (int i = 0; i < frame.AspectCount; i++)
        {
            Assert.Equal(expected.AspectsToNatal[i].First, frame.Aspects[i].First);
            Assert.Equal(expected.AspectsToNatal[i].Second, frame.Aspects[i].Second);
            Assert.Equal(expected.AspectsToNatal[i].Type, frame.Aspects[i].Type);
        }
    }

    [Fact]
    public void Evaluate_does_not_allocate()
    {
        var timeline = new SkyTimeline(_eph, new SkyTimelineOptions
        {
            HouseLocation = Madrid,
            HalfSpanDays = 2,
        });
        double center = _eph.JulianDay(2026, 12, 10, 0);
        timeline.Build(center);
        var natal = new ChartFrame();
        Assert.True(timeline.TryEvaluate(center - 1, ZodiacMode.Tropical, natal));
        var frame = new ChartFrame();

        Run(timeline, center, frame, natal); // calentamiento (JIT)
        long before = GC.GetAllocatedBytesForCurrentThread();
        Run(timeline, center, frame, natal);
        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);

        static void Run(SkyTimeline timeline, double center, ChartFrame frame, ChartFrame natal)
        {
            for (int i = 0; i < 2000; i++)
            {
                double jd = center - 1.5 + i * 0.0015;
                ZodiacMode mode = (i & 1) == 0 ? ZodiacMode.Tropical : ZodiacMode.Sidereal;
                timeline.TryEvaluate(jd, mode, frame);
                timeline.TryEvaluate(jd, mode, frame, natal);
            }
        }
    }

    [Fact]
    public void Streaming_quick_build_shows_the_instant_and_adopts_the_full_window_from_the_background()
    {
        // Ciudad: casas y posiciones topocéntricas, ±7 días. La ventana corta (±1 día) se construye de forma síncrona;
        // la completa llega del hilo de fondo con el mismo centro y debe sustituirla.
        var madrid = new GeoLocation(40.4165, -3.70256, 667);
        var options = new SkyTimelineOptions
        {
            HouseLocation = madrid, HouseSystem = HouseSystem.Placidus, Topocentric = madrid, HalfSpanDays = 7,
        };
        using var streaming = new StreamingSkyTimeline(_eph, options);
        double jd = _eph.JulianDay(2026, 12, 22, 19.9);
        streaming.BuildNow(jd, 1);
        Assert.True(streaming.Active.Covers(jd));
        Assert.Equal(2.0, streaming.Active.EndJd - streaming.Active.StartJd, 9);

        var quick = new ChartFrame();
        Assert.True(streaming.TryEvaluate(jd, ZodiacMode.Tropical, quick));
        Assert.False(streaming.Active.Covers(jd + 3));

        Assert.True(SpinWait.SpinUntil(() => !streaming.IsPrefetching, 30000));
        var full = new ChartFrame();
        Assert.True(streaming.TryEvaluate(jd, ZodiacMode.Tropical, full));
        Assert.Equal(14.0, streaming.Active.EndJd - streaming.Active.StartJd, 9);
        Assert.True(streaming.TryEvaluate(jd + 3, ZodiacMode.Tropical, new ChartFrame()));
        Assert.True(streaming.TryEvaluate(jd, ZodiacMode.Tropical, full));

        // Mismo muestreo en ambas ventanas: las posiciones y las casas coinciden y siguen a < 1" de Swiss Ephemeris.
        var calc = new CalculationOptions(ZodiacSettings.Tropical, madrid);
        for (int i = 0; i < quick.Count; i++)
        {
            Arcsec.AngleEqual(quick.Positions[i].Longitude, full.Positions[i].Longitude, 0.01, quick.Positions[i].Body.ToString());
            Arcsec.AngleEqual(_eph.Calculate(jd, quick.Positions[i].Body, calc).Longitude, quick.Positions[i].Longitude, 1,
                quick.Positions[i].Body.ToString());
        }

        Assert.True(quick.HasHouses && full.HasHouses);
        Arcsec.AngleEqual(quick.Houses.Ascendant, full.Houses.Ascendant, 0.01, "ASC");
        Arcsec.AngleEqual(_eph.CalculateHouses(jd, madrid, HouseSystem.Placidus, ZodiacSettings.Tropical).Ascendant,
            quick.Houses.Ascendant, 1, "ASC frente a Swiss Ephemeris");
    }

    [Fact]
    public void Streaming_dispose_does_not_wait_for_a_running_prefetch()
    {
        var madrid = new GeoLocation(40.4165, -3.70256, 667);
        var options = new SkyTimelineOptions
        {
            HouseLocation = madrid, HouseSystem = HouseSystem.Placidus, Topocentric = madrid, HalfSpanDays = 7,
        };
        var streaming = new StreamingSkyTimeline(_eph, options);
        streaming.BuildNow(_eph.JulianDay(2026, 12, 22, 0), 0.25);
        Assert.True(streaming.IsPrefetching);
        var watch = System.Diagnostics.Stopwatch.StartNew();
        streaming.Dispose();
        // El precálculo completo tarda cientos de ms; soltarlo no debe esperar a que acabe.
        Assert.True(watch.ElapsedMilliseconds < 100, $"Dispose tardó {watch.ElapsedMilliseconds} ms");
        streaming.Dispose();
        Assert.Throws<ObjectDisposedException>(() => streaming.BuildNow(0));
    }

    [Fact]
    public void Streaming_prefetches_in_background_without_allocating_on_caller_thread()
    {
        var options = new SkyTimelineOptions { Bodies = CelestialBodies.Planets, HalfSpanDays = 4 };
        using var streaming = new StreamingSkyTimeline(_eph, options);
        double start = _eph.JulianDay(2026, 12, 10, 0);
        streaming.BuildNow(start);
        var frame = new ChartFrame();
        var calc = CalculationOptions.Geocentric(ZodiacSettings.Tropical);
        Assert.True(streaming.TryEvaluate(start, ZodiacMode.Tropical, frame)); // calentamiento

        // Avanza 40 días (10 ventanas) a 0,05 días por "frame", esperando al hilo de fondo cuando hace falta.
        long allocated = 0;
        int stalls = 0;
        double jd = start;
        double lastMoon = double.NaN;
        for (int i = 0; i < 800; i++)
        {
            jd += 0.05;
            long before = GC.GetAllocatedBytesForCurrentThread();
            bool ok = streaming.TryEvaluate(jd, ZodiacMode.Tropical, frame);
            allocated += GC.GetAllocatedBytesForCurrentThread() - before;
            if (!ok)
            {
                stalls++;
                SpinWait.SpinUntil(() => !streaming.IsPrefetching, 5000);
                before = GC.GetAllocatedBytesForCurrentThread();
                ok = streaming.TryEvaluate(jd, ZodiacMode.Tropical, frame);
                allocated += GC.GetAllocatedBytesForCurrentThread() - before;
                if (!ok)
                {
                    SpinWait.SpinUntil(() => !streaming.IsPrefetching, 5000);
                    ok = streaming.TryEvaluate(jd, ZodiacMode.Tropical, frame);
                }
            }

            Assert.True(ok, $"Sin datos en el paso {i}");
            if (i % 97 == 0)
            {
                Assert.True(frame.TryGet(CelestialBody.Moon, out BodyPosition moon));
                Arcsec.AngleEqual(_eph.Calculate(jd, CelestialBody.Moon, calc).Longitude, moon.Longitude, 0.5, "Luna");
                lastMoon = moon.Longitude;
            }
        }

        Assert.False(double.IsNaN(lastMoon));
        Assert.Null(streaming.LastError);
        Assert.Equal(0, allocated);
        Assert.True(streaming.Active.CenterJd > start + 30, "La ventana activa debe haber avanzado con el tiempo");
        Assert.True(stalls < 20, $"Demasiadas esperas: {stalls}");
    }

    [Fact]
    public void Julian_calendar_round_trips_and_matches_swe_julday()
    {
        var random = new Random(42);
        for (int i = 0; i < 2000; i++)
        {
            int year = random.Next(1800, 2400);
            int month = random.Next(1, 13);
            int day = random.Next(1, 29);
            double hour = random.Next(0, 86400) / 3600.0;
            double jd = JulianDate.ToJulianDay(year, month, day, hour);
            Assert.Equal(_eph.JulianDay(year, month, day, hour), jd, 9);

            JulianDate.FromJulianDay(jd, out int y, out int m, out int d, out int h, out int min, out int s);
            var expected = new DateTime(year, month, day).AddSeconds(Math.Round(hour * 3600));
            Assert.Equal(expected, new DateTime(y, m, d, h, min, s));
        }

        // Acarreo: 23:59:59.6 se redondea al día siguiente.
        JulianDate.FromJulianDay(JulianDate.ToJulianDay(2026, 12, 31, 23 + 59 / 60.0 + 59.6 / 3600),
            out int yy, out int mm, out int dd, out int hh, out int mi, out int ss);
        Assert.Equal(new DateTime(2027, 1, 1, 0, 0, 0), new DateTime(yy, mm, dd, hh, mi, ss));
    }

    /// <summary>
    /// Un precálculo que falla siempre (aquí, el servicio de efemérides ya cerrado) no se relanza en cada frame:
    /// espera 250 ms, 500 ms… entre intentos e informa del error.
    /// </summary>
    [Fact]
    public void Streaming_backs_off_after_persistent_prefetch_failures()
    {
        var service = new EphemerisService(EphemerisFixture.FindEpheDirectory());
        var options = new SkyTimelineOptions { Bodies = [CelestialBody.Sun], HalfSpanDays = 4 };
        using var streaming = new StreamingSkyTimeline(service, options);
        double start = service.JulianDay(2026, 1, 1, 0);
        streaming.BuildNow(start);
        var frame = new ChartFrame();
        Assert.True(streaming.TryEvaluate(start, ZodiacMode.Tropical, frame));
        Assert.Equal(0, streaming.ConsecutiveFailures);
        service.Dispose();

        // ~600 ms de "frames" fuera de la ventana: cada uno pediría una ventana nueva, que ya no se puede construir.
        var clock = System.Diagnostics.Stopwatch.StartNew();
        int frames = 0;
        while (clock.ElapsedMilliseconds < 600)
        {
            Assert.False(streaming.TryEvaluate(start + 30, ZodiacMode.Tropical, frame));
            frames++;
            Thread.Sleep(2);
        }

        SpinWait.SpinUntil(() => !streaming.IsPrefetching, 5000);
        Assert.NotNull(streaming.LastError);
        // Intentos en 600 ms con 250 + 500 ms de espera: 2 o 3 (sin espera serían tantos como frames).
        Assert.InRange(streaming.ConsecutiveFailures, 1, 3);
        // Los frames son muchos más que los intentos. No se exige un número fijo de frames: en un equipo cargado
        // (integración continua, tests en paralelo) Thread.Sleep(2) puede durar bastante más de 2 ms.
        Assert.True(frames >= 10, $"Solo {frames} frames en 600 ms.");
        Assert.True(frames > 3 * streaming.ConsecutiveFailures);
        // La ventana activa sigue sirviendo su rango.
        Assert.True(streaming.TryEvaluate(start + 1, ZodiacMode.Tropical, frame));
    }
}
