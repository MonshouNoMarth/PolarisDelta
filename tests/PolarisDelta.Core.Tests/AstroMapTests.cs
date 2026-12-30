using System;
using System.Linq;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.AstroMap;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Timeline;
using Xunit;
using Xunit.Abstractions;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// Astrocartografía frente a Swiss Ephemeris C 2.10.03 (<see cref="AstroMapReferenceData"/>, generado con
/// tests/tools/generate_astromap_reference.py sin la fórmula del ángulo horario: MC con el ARMC de
/// <c>swe_houses_ex</c> y ASC/DSC como raíces de la altura verdadera de <c>swe_azalt</c>). Sol a Plutón en 2026,
/// 1902 y 2350, latitudes de −60° a 60°: &lt; 1" en longitud geográfica, tanto con muestras exactas como con el
/// precálculo interpolado que usa el mapa.
/// </summary>
[Collection(EphemerisCollection.Name)]
public sealed class AstroMapTests
{
    private const double Tolerance = 1.0;

    private readonly EphemerisService _eph;
    private readonly ITestOutputHelper _output;

    public AstroMapTests(EphemerisFixture fixture, ITestOutputHelper output)
    {
        _eph = fixture.Service;
        _output = output;
    }

    [Fact]
    public void Lines_from_exact_samples_match_swiss_ephemeris_c()
    {
        Span<double> ecliptic = stackalloc double[6];
        Span<double> equatorial = stackalloc double[6];
        double worst = 0;
        foreach (AstroMapReference r in AstroMapReferenceData.Lines)
        {
            Assert.True(_eph.TryCalculateTropicalSample(r.Jd, r.Body, null, ecliptic, equatorial, out string? error),
                error);
            worst = Math.Max(worst, Check(r, equatorial[0], equatorial[1], _eph.SiderealTime(r.Jd)));
        }

        _output.WriteLine($"{AstroMapReferenceData.Lines.Length} líneas, máx. {worst:F4}\"");
    }

    [Fact]
    public void Lines_from_the_interpolated_timeline_match_swiss_ephemeris_c()
    {
        var frame = new ChartFrame();
        var lines = new AstroMapLines();
        double worst = 0;
        foreach (IGrouping<double, AstroMapReference> instant in AstroMapReferenceData.Lines.GroupBy(r => r.Jd))
        {
            // Centro desplazado para que el instante no coincida con una muestra; Lahiri: el zodiaco no influye.
            var timeline = new SkyTimeline(_eph, new SkyTimelineOptions { HalfSpanDays = 3 });
            timeline.Build(instant.Key + 0.37);
            Assert.True(timeline.TryEvaluate(instant.Key, ZodiacMode.Sidereal, frame));
            lines.Compute(frame);
            Assert.Equal(instant.Key, lines.JulianDayUt);
            foreach (AstroMapReference r in instant)
            {
                int i = lines.IndexOf(r.Body);
                Assert.True(i >= 0, r.Body.ToString());
                worst = Math.Max(worst,
                    Check(r, lines.RightAscensionAt(i), lines.DeclinationAt(i), lines.SiderealTime));
                Arcsec.AngleEqual(r.Midheaven, lines.MidheavenLongitude(i), Tolerance, $"{r.Body} MC (frame)");
                Arcsec.AngleEqual(r.Midheaven + 180, lines.ImumCoeliLongitude(i), Tolerance, $"{r.Body} IC");
            }
        }

        _output.WriteLine($"Precálculo: máx. {worst:F4}\"");
    }

    [Theory]
    [InlineData(23.4)]
    [InlineData(-18.0)]
    [InlineData(0.7)]
    [InlineData(-28.5)]
    [InlineData(0.0)]
    public void Horizon_curve_points_lie_on_the_horizon_and_close_at_the_circumpolar_limit(double declination)
    {
        const double ra = 123.4;
        const double theta = 301.7;
        var lat = new double[AstroCartography.MaxCurvePoints];
        var asc = new double[AstroCartography.MaxCurvePoints];
        var dsc = new double[AstroCartography.MaxCurvePoints];
        int n = AstroCartography.HorizonCurve(ra, declination, theta, lat, asc, dsc);
        Assert.InRange(n, 2, AstroCartography.MaxCurvePoints);

        double limit = 90 - Math.Abs(declination);
        for (int k = 0; k < n; k++)
        {
            Assert.InRange(lat[k], -limit - 1e-9, limit + 1e-9);
            if (k > 0 && declination != 0)
                Assert.True(declination > 0 ? lat[k] > lat[k - 1] : lat[k] < lat[k - 1], $"orden en {k}");

            // Altura geométrica 0 en ambos puntos (sen h = sen φ sen δ + cos φ cos δ cos H).
            Assert.InRange(Altitude(ra, declination, theta, lat[k], asc[k]), -1e-9, 1e-9);
            Assert.InRange(Altitude(ra, declination, theta, lat[k], dsc[k]), -1e-9, 1e-9);

            if (Math.Abs(lat[k]) < limit - 1e-6 && declination != 0)
            {
                Assert.True(AstroCartography.TryHorizonLongitude(ra, declination, theta, lat[k], true, out double r));
                Arcsec.AngleEqual(r, asc[k], 1e-6, "ASC");
                // Saliendo: el ángulo horario es negativo (al este del meridiano).
                Assert.True(AngleMath.Normalize180(theta + asc[k] - ra) <= 0);
            }
        }

        if (declination != 0)
        {
            // Extremos: H₀ = 0° y 180°, ASC y DSC coinciden.
            Arcsec.AngleEqual(asc[0], dsc[0], 1e-6, "extremo inicial");
            Arcsec.AngleEqual(asc[n - 1], dsc[n - 1], 1e-6, "extremo final");
            Assert.Equal(limit, Math.Abs(lat[0]), 9);
            Assert.Equal(limit, Math.Abs(lat[n - 1]), 9);
        }

        Assert.False(AstroCartography.TryHorizonLongitude(ra, 23.4, theta, 70, true, out _));
    }

    [Fact]
    public void Compute_rejects_topocentric_frames_and_does_not_allocate()
    {
        var topo = new SkyTimeline(_eph, new SkyTimelineOptions
        {
            HalfSpanDays = 1,
            Topocentric = new GeoLocation(40.4165, -3.70256),
        });
        double jd = _eph.JulianDay(2026, 12, 20, 12);
        topo.Build(jd);
        var frame = new ChartFrame();
        Assert.True(topo.TryEvaluate(jd, ZodiacMode.Tropical, frame));
        var lines = new AstroMapLines();
        Assert.Throws<InvalidOperationException>(() => lines.Compute(frame));

        var geo = new SkyTimeline(_eph, new SkyTimelineOptions { HalfSpanDays = 1 });
        geo.Build(jd);
        Assert.True(geo.TryEvaluate(jd, ZodiacMode.Tropical, frame));
        lines.Compute(frame);

        long before = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 200; i++)
        {
            geo.TryEvaluate(jd + i * 0.001, ZodiacMode.Tropical, frame);
            lines.Compute(frame);
        }

        Assert.Equal(0, GC.GetAllocatedBytesForCurrentThread() - before);
    }

    private static double Check(in AstroMapReference r, double ra, double dec, double theta)
    {
        double mc = AstroCartography.MidheavenLongitude(ra, theta);
        Arcsec.AngleEqual(r.Midheaven, mc, Tolerance, $"{r.Body} MC JD {r.Jd}");
        Assert.True(AstroCartography.TryHorizonLongitude(ra, dec, theta, r.Latitude, true, out double asc));
        Assert.True(AstroCartography.TryHorizonLongitude(ra, dec, theta, r.Latitude, false, out double dsc));
        Arcsec.AngleEqual(r.Ascendant, asc, Tolerance, $"{r.Body} ASC {r.Latitude}° JD {r.Jd}");
        Arcsec.AngleEqual(r.Descendant, dsc, Tolerance, $"{r.Body} DSC {r.Latitude}° JD {r.Jd}");
        return Math.Max(Math.Abs(AngleMath.Normalize180(mc - r.Midheaven)),
            Math.Max(Math.Abs(AngleMath.Normalize180(asc - r.Ascendant)),
                Math.Abs(AngleMath.Normalize180(dsc - r.Descendant)))) * 3600;
    }

    private static double Altitude(double ra, double dec, double theta, double lat, double lon)
    {
        const double d = Math.PI / 180;
        double h = (theta + lon - ra) * d;
        return Math.Sin(lat * d) * Math.Sin(dec * d) + Math.Cos(lat * d) * Math.Cos(dec * d) * Math.Cos(h);
    }
}
