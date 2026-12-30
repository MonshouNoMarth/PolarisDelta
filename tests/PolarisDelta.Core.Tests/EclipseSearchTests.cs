using System;
using System.Linq;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Eclipses;
using PolarisDelta.Core.Ephemeris;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// Eclipses 2000–2050 frente a Swiss Ephemeris C 2.10.03 (<see cref="EclipseReferenceData"/>, generado con
/// tests/tools/generate_eclipse_reference.py): mismo tipo y Saros, máximo &lt; 0,1 s, contactos &lt; 5 s, magnitudes
/// &lt; 1e-4 y lugar del máximo &lt; 3 km; y comprobación de tres eclipses frente a los valores publicados por la
/// NASA (Five Millennium Canon, F. Espenak).
/// </summary>
[Collection(EphemerisCollection.Name)]
public sealed class EclipseSearchTests
{
    private readonly EphemerisService _eph;

    public EclipseSearchTests(EphemerisFixture fixture)
    {
        _eph = fixture.Service;
    }

    [Fact]
    public void Finds_the_same_eclipses_as_swiss_ephemeris_c()
    {
        Eclipse[] found = new EclipseSearch(_eph).Find(EclipseReferenceData.StartJd, EclipseReferenceData.EndJd,
            solar: true, lunar: true, ZodiacSettings.Tropical);
        EclipseReference[] expected = EclipseReferenceData.Eclipses;
        Assert.Equal(expected.Length, found.Length);
        Assert.Equal(expected.Count(e => e.Kind == EclipseKind.Solar), found.Count(e => e.Kind == EclipseKind.Solar));

        double maxSeconds = 0;
        double maxKm = 0;
        double maxContact = 0;
        for (int i = 0; i < expected.Length; i++)
        {
            EclipseReference x = expected[i];
            Eclipse e = found[i];
            string label = $"#{i} {x.Kind} {x.MaximumJd:F3}";
            Assert.Equal(x.Kind, e.Kind);
            Assert.True(x.Type == e.Type, $"{label}: tipo {e.Type}, esperado {x.Type}");
            Assert.Equal(x.Central, e.IsCentral);
            Assert.Equal(x.SarosSeries, e.SarosSeries);
            Assert.Equal(x.SarosMember, e.SarosMember);
            maxSeconds = Math.Max(maxSeconds, SameTime(x.MaximumJd, e.MaximumJd, MaximumSeconds, label + " máximo"));
            maxContact = Math.Max(maxContact, SameTime(x.BeginJd, e.BeginJd, ContactSeconds, label + " inicio"));
            maxContact = Math.Max(maxContact, SameTime(x.EndJd, e.EndJd, ContactSeconds, label + " fin"));
            maxContact = Math.Max(maxContact, SameTime(x.TotalBeginJd, e.TotalBeginJd, ContactSeconds,
                label + " inicio de la fase total/central"));
            maxContact = Math.Max(maxContact, SameTime(x.TotalEndJd, e.TotalEndJd, ContactSeconds,
                label + " fin de la fase total/central"));
            Assert.True(Math.Abs(x.Magnitude - e.Magnitude) < 1e-4, $"{label}: magnitud {e.Magnitude} ≠ {x.Magnitude}");
            if (x.Kind == EclipseKind.Lunar)
            {
                Assert.True(Math.Abs(x.PenumbralMagnitude - e.PenumbralMagnitude) < 1e-4, label);
            }
            else
            {
                // Distancia sobre la superficie entre los dos lugares del máximo. Con la sombra rasante (eclipses
                // cerca de los polos o no centrales) el lugar está mal condicionado y SwissEphNet (2.08) y el C
                // (2.10.03) difieren algo más.
                double km = SurfaceKm(x.MaximumLatitude, x.MaximumLongitude, e.MaximumLatitude, e.MaximumLongitude);
                maxKm = Math.Max(maxKm, km);
                Assert.True(km < Tolerance, $"{label}: lugar del máximo a {km:F2} km");
            }
        }

        // Medido: máximo 0,009 s; contactos 2,4 s (entrada en la penumbra, rasante); lugar 1,9 km.
        Assert.True(maxSeconds < MaximumSeconds && maxContact < ContactSeconds && maxKm < Tolerance);
    }

    [Theory]
    // 2017-08-21: eclipse total, máximo 18:25:32 UT en 36°58'N 87°40'W.
    [InlineData(2017, 8, 21, 18, 25, 32, true, 36.97, -87.67, EclipseType.Total)]
    // 2024-04-08: eclipse total, máximo 18:17:20 UT en 25°17'N 104°08'W.
    [InlineData(2024, 4, 8, 18, 17, 20, true, 25.29, -104.14, EclipseType.Total)]
    // 2022-11-08: eclipse lunar total, máximo 10:59:11 UT.
    [InlineData(2022, 11, 8, 10, 59, 11, false, double.NaN, double.NaN, EclipseType.Total)]
    public void Agrees_with_published_nasa_values(int year, int month, int day, int hour, int minute, int second,
        bool solar, double latitude, double longitude, EclipseType type)
    {
        double jd = JulianDate.ToJulianDay(year, month, day, hour + minute / 60.0 + second / 3600.0);
        Eclipse e = new EclipseSearch(_eph).Find(jd - 2, jd + 2, solar, !solar, ZodiacSettings.Tropical).Single();
        Assert.Equal(type, e.Type);
        // Tolerancias amplias: la NASA usa otro ΔT y otra efeméride; esto solo descarta errores gruesos.
        Assert.True(Math.Abs(e.MaximumJd - jd) * 86400 < 60, $"Δt {(e.MaximumJd - jd) * 86400:F0} s");
        if (!solar) return;
        Assert.True(Math.Abs(e.MaximumLatitude - latitude) < 0.1, $"latitud {e.MaximumLatitude}");
        Assert.True(Math.Abs(e.MaximumLongitude - longitude) < 0.1, $"longitud {e.MaximumLongitude}");
    }

    [Fact]
    public void Eclipses_happen_near_the_nodes_and_longitudes_follow_the_zodiac()
    {
        Eclipse[] tropical = new EclipseSearch(_eph).Find(2461041.5, 2461041.5 + 3 * 365.25, true, true,
            ZodiacSettings.Tropical);
        Eclipse[] sidereal = new EclipseSearch(_eph).Find(2461041.5, 2461041.5 + 3 * 365.25, true, true,
            ZodiacSettings.Sidereal(Ayanamsa.Lahiri));
        Assert.Equal(tropical.Select(e => e.MaximumJd), sidereal.Select(e => e.MaximumJd));
        for (int i = 0; i < tropical.Length; i++)
        {
            Eclipse e = tropical[i];
            // Luna a menos de ~1,6° de la eclíptica.
            Assert.InRange(Math.Abs(e.MoonLatitude), 0, 1.6);
            // Solar: conjunción; lunar: oposición (a menos de ~1° en el máximo).
            double elongation = Math.Abs(AngleMath.Normalize180(e.MoonLongitude - e.SunLongitude));
            if (e.Kind == EclipseKind.Solar) Assert.InRange(elongation, 0, 1.0);
            else Assert.InRange(elongation, 179, 180);
            double ayanamsa = _eph.GetAyanamsa(e.MaximumJd, Ayanamsa.Lahiri);
            Assert.True(Math.Abs(AngleMath.Normalize180(e.SunLongitude - ayanamsa - sidereal[i].SunLongitude)) * 3600 < 0.01);
        }
    }

    [Fact]
    public void Rejects_invalid_requests_and_reports_out_of_range()
    {
        var search = new EclipseSearch(_eph);
        Assert.Throws<ArgumentException>(() => search.Find(10, 5, true, true, ZodiacSettings.Tropical));
        Assert.Throws<ArgumentException>(() => search.Find(0, 10, false, false, ZodiacSettings.Tropical));
        Assert.Throws<ArgumentException>(() => search.Find(2451545, 2451545 + 250 * 365.25, true, false,
            ZodiacSettings.Tropical));
        Assert.Throws<EphemerisException>(() => search.Find(2597641.5 + 100, 2597641.5 + 400, true, false,
            ZodiacSettings.Tropical));
    }

    /// <summary>Lugar del máximo de los eclipses solares: 3 km.</summary>
    private const double Tolerance = 3.0;

    private static double SurfaceKm(double lat1, double lon1, double lat2, double lon2)
    {
        double p1 = lat1 * Math.PI / 180, p2 = lat2 * Math.PI / 180;
        double dl = (lon2 - lon1) * Math.PI / 180;
        double c = Math.Sin(p1) * Math.Sin(p2) + Math.Cos(p1) * Math.Cos(p2) * Math.Cos(dl);
        return 6371.0 * Math.Acos(Math.Clamp(c, -1, 1));
    }

    /// <summary>Instante del máximo: 0,1 s.</summary>
    private const double MaximumSeconds = 0.1;

    /// <summary>Contactos: 5 s (los de la penumbra y los rasantes están mal condicionados: un error de 0,1" en la
    /// geometría mueve el contacto varios segundos).</summary>
    private const double ContactSeconds = 5;

    private static double SameTime(double expected, double actual, double tolerance, string label)
    {
        if (double.IsNaN(expected))
        {
            Assert.True(double.IsNaN(actual), $"{label}: debería no existir");
            return 0;
        }

        double seconds = Math.Abs(expected - actual) * 86400;
        Assert.True(seconds < tolerance, $"{label}: Δt {seconds:F2} s");
        return seconds;
    }

    [Fact]
    public void A_search_across_the_1800_file_switch_finds_the_eclipses_of_both_files()
    {
        // Máximos de Swiss Ephemeris C 2.10.03 (pyswisseph), un proceso por fichero: 1799 con sepl_12, 1800 con
        // sepl_18 (pyswisseph tampoco tolera alternarlos).
        double[] expected =
        [
            2378240.4943765844, 2378255.5088906977, 2378269.816395601, 2378432.223231355, 2378447.068060416,
            2378595.184545755, 2378609.516452584, 2378771.4071525102, 2378786.8691373295,
        ];
        Eclipse[] found = new EclipseSearch(_eph).Find(_eph.JulianDay(1799, 1, 1, 0), _eph.JulianDay(1801, 1, 1, 0),
            solar: true, lunar: true, ZodiacSettings.Tropical);
        Assert.Equal(expected.Length, found.Length);
        for (int i = 0; i < expected.Length; i++)
            // 0,5 s: hacia 1800 la tabla de ΔT de SwissEphNet 2.08 difiere ~0,3 s de la de C 2.10.03 (lo mismo con
            // una efeméride recién abierta: no es el cambio de fichero).
            Assert.True(Math.Abs(found[i].MaximumJd - expected[i]) * 86400 < 0.5, $"#{i}: {(found[i].MaximumJd - expected[i]) * 86400:F3} s");
    }
}
