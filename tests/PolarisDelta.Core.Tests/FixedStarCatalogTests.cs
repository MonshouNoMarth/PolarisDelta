using System;
using System.IO;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Modules;
using PolarisDelta.Core.Stars;
using PolarisDelta.Core.Timeline;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// Catálogo completo de <c>sefstars.txt</c>, sus posiciones (<see cref="FixedStarSky"/>) frente a Swiss Ephemeris C y
/// las cuatro Estrellas Reales de Persia en la carta natal.
/// </summary>
[Collection(EphemerisCollection.Name)]
public sealed class FixedStarCatalogTests
{
    private const double Tolerance = 1.0; // segundos de arco
    private static readonly GeoLocation Madrid = new(40.4165, -3.70256, 667);
    private readonly EphemerisService _eph;
    private readonly FixedStarCatalog _catalog;

    public FixedStarCatalogTests(EphemerisFixture fixture)
    {
        _eph = fixture.Service;
        _catalog = FixedStarCatalog.Load(Path.Combine(EphemerisFixture.FindEpheDirectory(), "sefstars.txt"));
    }

    [Fact]
    public void Catalog_has_one_entry_per_designation_with_names_and_magnitudes()
    {
        Assert.Equal(1117, _catalog.Count);
        Assert.Equal(1357, _catalog.RecordCount);

        FixedStarEntry aldebaran = _catalog[_catalog.IndexOf("alTau")];
        Assert.Equal("Aldebaran", aldebaran.Name);
        Assert.Equal("Rohini", aldebaran.AlternateNames);
        Assert.Equal(0.86, aldebaran.Magnitude);
        Assert.Equal(0, aldebaran.RoyalIndex);
        Assert.Equal("Deneb", _catalog[_catalog.IndexOf("alCyg")].Name);
        Assert.True(double.IsNaN(_catalog[_catalog.IndexOf("GA")].Magnitude)); // Great Attractor: 999.99
        Assert.True(double.IsNaN(_catalog[_catalog.IndexOf("ZE200")].Magnitude)); // punto de referencia (0° J2000)
        Assert.True(double.IsNaN(_catalog[_catalog.IndexOf("GPPlan")].Magnitude));

        FixedStarEntry delta = _catalog[_catalog.IndexOf("deAnd")];
        Assert.Equal(string.Empty, delta.Name);
        Assert.False(delta.IsRoyal);

        for (int r = 0; r < RoyalStars.Count; r++)
        {
            FixedStarEntry e = _catalog[_catalog.IndexOf(RoyalStars.Nomenclatures[r])];
            Assert.Equal(RoyalStars.Names[r], e.Name);
            Assert.Equal(r, e.RoyalIndex);
        }

        int royal = 0;
        foreach (FixedStarEntry e in _catalog.Entries)
            if (e.IsRoyal) royal++;
        Assert.Equal(4, royal);

        // Sirio es la más brillante; los objetos sin magnitud van al final.
        Assert.Equal("Sirius", _catalog[_catalog.ByMagnitude[0]].Name);
        Assert.True(double.IsNaN(_catalog[_catalog.ByMagnitude[^1]].Magnitude));
        Assert.Equal(_catalog.Count, _catalog.ByName.Length);
    }

    [Fact]
    public void Catalog_rejects_malformed_records()
    {
        Assert.Throws<FormatException>(() => FixedStarCatalog.Load(new StringReader("Aldebaran,alTau,ICRS,04,35\n")));
        Assert.Throws<FormatException>(() => FixedStarCatalog.Load(new StringReader(
            "Aldebaran,alTau,ICRS,04,35,55.2,+16,30,33.4,63.45,-188.94,54.26,48.94,x,16,629\n")));
    }

    [Fact]
    public void Whole_catalog_matches_swiss_ephemeris_c_within_one_arcsecond()
    {
        int checkedRows = 0;
        string? lastInstant = null;
        bool lastLahiri = false;
        FixedStarSky? sky = null;
        foreach (StarReference r in StarReferenceData.Positions)
        {
            if (sky is null || r.Instant != lastInstant || r.Lahiri != lastLahiri)
            {
                ZodiacSettings zodiac = r.Lahiri ? ZodiacSettings.Sidereal(Ayanamsa.Lahiri) : ZodiacSettings.Tropical;
                sky = FixedStarSky.Compute(_eph, _catalog, r.JulianDayUt, zodiac);
                Assert.Empty(sky.Unavailable);
                Assert.Equal(_catalog.Count, sky.ByLongitude.Length);
                for (int k = 1; k < sky.ByLongitude.Length; k++)
                    Assert.True(sky.Longitudes[sky.ByLongitude[k - 1]] <= sky.Longitudes[sky.ByLongitude[k]]);
                lastInstant = r.Instant;
                lastLahiri = r.Lahiri;
            }

            int i = _catalog.IndexOf(r.Nomenclature);
            Assert.True(i >= 0, r.Nomenclature);
            Assert.True(sky.Available[i], r.Nomenclature);
            string what = $"{r.Instant} {(r.Lahiri ? "Lahiri" : "tropical")} {r.Nomenclature}";
            Arcsec.AngleEqual(r.Longitude, sky.Longitudes[i], Tolerance, what + " longitud");
            Arcsec.ValueEqual(r.Latitude, sky.Latitudes[i], Tolerance, what + " latitud");
            Arcsec.ValueEqual(r.Declination, sky.Declinations[i], Tolerance, what + " declinación");
            checkedRows++;
        }

        Assert.True(checkedRows > 300);
    }

    [Fact]
    public void Natal_chart_has_the_four_royal_stars_apart_from_the_fixed_stars()
    {
        var birth = new BirthData(new DateTime(2001, 1, 1, 15, 0, 0), "Europe/Madrid", Madrid);
        foreach (ZodiacSettings zodiac in new[] { ZodiacSettings.Tropical, ZodiacSettings.Sidereal(Ayanamsa.Lahiri) })
        {
            Chart natal = new PersonalModule(new ChartCalculator(_eph)).Natal(birth, HouseSystem.Placidus, zodiac);
            Assert.Equal(RoyalStars.Count, natal.RoyalStars.Length);
            foreach (FixedStarPosition s in natal.FixedStars)
                Assert.True(RoyalStars.IndexOfSwissName(s.Name) < 0, s.Name + " no debe repetirse en Estrellas fijas");

            FixedStarSky sky = FixedStarSky.Compute(_eph, _catalog, natal.JulianDayUt, zodiac);
            for (int r = 0; r < RoyalStars.Count; r++)
            {
                FixedStarPosition s = natal.RoyalStars[r];
                Assert.Equal(r, RoyalStars.IndexOfSwissName(s.Name));
                int i = _catalog.IndexOf(RoyalStars.Nomenclatures[r]);
                // Mismo cálculo por nombre (carta) y por número de registro (lista completa).
                Assert.Equal(sky.Longitudes[i], AngleMath.Normalize360(s.Longitude), 9);
                Assert.Equal(sky.Declinations[i], s.Declination, 9);
            }

            var frame = new ChartFrame();
            frame.CopyFrom(natal);
            Assert.Equal(RoyalStars.Count, frame.RoyalStarCount);
            for (int r = 0; r < RoyalStars.Count; r++)
                Assert.Equal(natal.RoyalStars[r].Longitude, frame.RoyalStars[r].Longitude);
        }
    }

    [Fact]
    public void Worker_delivers_the_requested_sky_without_allocating_on_the_caller_thread()
    {
        using var worker = new FixedStarSkyWorker(_eph, _catalog);
        double jd = _eph.JulianDay(2026, 12, 20, 12);
        ZodiacSettings zodiac = ZodiacSettings.Sidereal(Ayanamsa.Lahiri);
        FixedStarSky expected = worker.ComputeNow(jd + 1, zodiac);

        Assert.False(worker.TryTake(out _));
        long before = GC.GetAllocatedBytesForCurrentThread();
        worker.Request(jd, ZodiacSettings.Tropical); // sustituida por la siguiente
        worker.Request(jd + 1, zodiac);
        FixedStarSky? sky = null;
        var deadline = DateTime.UtcNow.AddSeconds(30);
        while (DateTime.UtcNow < deadline)
        {
            if (worker.TryTake(out FixedStarSky taken) && taken.JulianDayUt == jd + 1)
            {
                sky = taken;
                break;
            }

            System.Threading.Thread.Sleep(5);
        }

        long allocated = GC.GetAllocatedBytesForCurrentThread() - before;
        Assert.NotNull(sky);
        Assert.Equal(0, allocated);
        Assert.Equal(zodiac, sky.Zodiac);
        Assert.Null(worker.LastError);
        for (int i = 0; i < _catalog.Count; i++)
            Assert.Equal(expected.Longitudes[i], sky.Longitudes[i]);
    }
}
