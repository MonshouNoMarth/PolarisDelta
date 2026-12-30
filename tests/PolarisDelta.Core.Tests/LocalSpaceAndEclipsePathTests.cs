using System;
using System.Linq;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.AstroMap;
using PolarisDelta.Core.Eclipses;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Geo;
using PolarisDelta.Core.Timeline;
using Xunit;
using Xunit.Abstractions;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// Espacio Local y trayectoria de eclipses frente a Swiss Ephemeris C 2.10.03 (<see cref="AstroMapReferenceData"/>):
/// acimut y altura de <c>swe_azalt</c> (5 ciudades × 10 cuerpos × 3 instantes) &lt; 1" con el precálculo; línea
/// central de <c>swe_sol_eclipse_where</c> cada 10 minutos en cuatro eclipses (total, anular e híbrido) &lt; 1 km
/// llamando a SwissEphNet y &lt; 1 km interpolando la trayectoria muestreada (cada minuto, subdividida cerca de los contactos).
/// </summary>
[Collection(EphemerisCollection.Name)]
public sealed class LocalSpaceAndEclipsePathTests
{
    private readonly EphemerisService _eph;
    private readonly ITestOutputHelper _output;

    public LocalSpaceAndEclipsePathTests(EphemerisFixture fixture, ITestOutputHelper output)
    {
        _eph = fixture.Service;
        _output = output;
    }

    [Fact]
    public void Azimuths_match_swe_azalt()
    {
        var frame = new ChartFrame();
        var lines = new AstroMapLines();
        double worstAz = 0;
        double worstAlt = 0;
        foreach (IGrouping<double, AstroMapAzimuth> instant in AstroMapReferenceData.Azimuths.GroupBy(r => r.Jd))
        {
            var timeline = new SkyTimeline(_eph, new SkyTimelineOptions { HalfSpanDays = 3 });
            timeline.Build(instant.Key - 0.41);
            Assert.True(timeline.TryEvaluate(instant.Key, ZodiacMode.Tropical, frame));
            foreach (IGrouping<(double, double), AstroMapAzimuth> city in instant.GroupBy(r => (r.Latitude, r.Longitude)))
            {
                lines.Compute(frame, new GeoLocation(city.Key.Item1, city.Key.Item2));
                Assert.True(lines.HasLocalSpace);
                foreach (AstroMapAzimuth r in city)
                {
                    int i = lines.IndexOf(r.Body);
                    Arcsec.AngleEqual(r.Azimuth, lines.AzimuthAt(i), 1.0, $"{r.Body} acimut {r.Latitude}");
                    Arcsec.ValueEqual(r.Altitude, lines.AltitudeAt(i), 1.0, $"{r.Body} altura {r.Latitude}");
                    worstAz = Math.Max(worstAz, Math.Abs(AngleMath.Normalize180(r.Azimuth - lines.AzimuthAt(i))) * 3600);
                    worstAlt = Math.Max(worstAlt, Math.Abs(r.Altitude - lines.AltitudeAt(i)) * 3600);

                    // El círculo máximo sale del lugar con ese rumbo, pasa por el antípoda y vuelve.
                    ReadOnlySpan<double> lat = lines.LocalSpaceLatitudes(i);
                    ReadOnlySpan<double> lon = lines.LocalSpaceLongitudes(i);
                    Assert.Equal(LocalSpace.GreatCirclePoints, lat.Length);
                    Assert.Equal(r.Latitude, lat[0], 9);
                    Assert.Equal(-r.Latitude, lat[90], 9);
                    Assert.Equal(r.Latitude, lat[^1], 9);
                    Arcsec.AngleEqual(r.Longitude + 180, lon[90], 1e-4, "antípoda");
                    Arcsec.AngleEqual(lines.AzimuthAt(i), Bearing(lat[0], lon[0], lat[1], lon[1]), 0.01, "rumbo inicial");
                }
            }
        }

        _output.WriteLine($"{AstroMapReferenceData.Azimuths.Length} acimuts: máx. {worstAz:F4}\", altura {worstAlt:F4}\"");
    }

    [Fact]
    public void Central_line_matches_swe_sol_eclipse_where()
    {
        var search = new EclipseSearch(_eph);
        double worstDirect = 0;
        double worstInterpolated = 0;
        foreach (IGrouping<double, AstroMapPathPoint> group in AstroMapReferenceData.EclipsePath.GroupBy(p => p.MaximumJd))
        {
            Eclipse eclipse = search.Find(group.Key - 1, group.Key + 1, solar: true, lunar: false,
                ZodiacSettings.Tropical).Single();
            EclipsePath path = EclipsePath.Compute(_eph, eclipse);
            Assert.True(path.Count > 60, $"{path.Count} puntos");
            foreach (AstroMapPathPoint p in group)
            {
                Assert.True(_eph.TrySolarEclipseCenter(p.Jd, out double lat, out double lon, out bool central, out _));
                Assert.True(central);
                worstDirect = Math.Max(worstDirect, PlaceCatalog.DistanceKm(p.Latitude, p.Longitude, lat, lon));
                Assert.True(path.TryInterpolate(p.Jd, out lat, out lon), $"fuera de la fase central: {p.Jd}");
                worstInterpolated = Math.Max(worstInterpolated,
                    PlaceCatalog.DistanceKm(p.Latitude, p.Longitude, lat, lon));
            }

            Assert.False(path.TryInterpolate(eclipse.TotalBeginJd - 0.01, out _, out _));
        }

        _output.WriteLine($"Línea central: directo máx. {worstDirect:F2} km, interpolado máx. {worstInterpolated:F2} km");
        Assert.True(worstDirect < 1, $"{worstDirect:F2} km");
        Assert.True(worstInterpolated < 1, $"{worstInterpolated:F2} km");
    }

    [Fact]
    public void Partial_eclipses_have_no_central_line()
    {
        // 2025-03-29: parcial.
        Eclipse eclipse = new EclipseSearch(_eph).Find(_eph.JulianDay(2025, 3, 28, 0), _eph.JulianDay(2025, 3, 31, 0),
            solar: true, lunar: false, ZodiacSettings.Tropical).Single();
        Assert.Equal(EclipseType.Partial, eclipse.Type);
        Assert.Equal(0, EclipsePath.Compute(_eph, eclipse).Count);
    }

    private static double Bearing(double lat1, double lon1, double lat2, double lon2)
    {
        const double d = Math.PI / 180;
        double y = Math.Sin((lon2 - lon1) * d) * Math.Cos(lat2 * d);
        double x = Math.Cos(lat1 * d) * Math.Sin(lat2 * d) - Math.Sin(lat1 * d) * Math.Cos(lat2 * d) * Math.Cos((lon2 - lon1) * d);
        return AngleMath.Normalize360(Math.Atan2(y, x) / d);
    }
}
