using System;
using System.IO;
using System.Linq;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.AstroMap;
using PolarisDelta.Core.Eclipses;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Export;
using PolarisDelta.Core.Layout;
using PolarisDelta.Core.Modules;
using PolarisDelta.Core.Stars;
using PolarisDelta.Core.Storage;
using PolarisDelta.Core.Timeline;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>
/// Límites exactos, argumentos no válidos y tablas completas: lo que las pruebas de mutación (<c>docs/VERIFICACION.md</c>)
/// mostraron que se podía cambiar sin que fallara ningún test.
/// </summary>
[Collection(EphemerisCollection.Name)]
public sealed class BoundaryTests
{
    private readonly EphemerisService _eph;

    public BoundaryTests(EphemerisFixture fixture)
    {
        _eph = fixture.Service;
    }

    [Fact]
    public void Coordinates_out_of_range_are_rejected()
    {
        foreach (double latitude in new[] { double.NaN, -90.001, 90.001 })
            Assert.Throws<ArgumentOutOfRangeException>(() => new GeoLocation(latitude, 0));
        foreach (double longitude in new[] { double.NaN, -180.001, 180.001 })
        {
            Assert.Throws<ArgumentOutOfRangeException>(() => new GeoLocation(0, longitude));
            Assert.Throws<ArgumentOutOfRangeException>(() => CivilTime.ToUtc(new DateTime(1600, 1, 1), "LMT", longitude));
        }

        Assert.Throws<ArgumentOutOfRangeException>(() => new GeoLocation(0, 0, double.NaN));
        foreach (int sign in new[] { -1, 1 })
        {
            Assert.Equal(90 * sign, new GeoLocation(90 * sign, 180 * sign).Latitude);
            Assert.Equal(new DateTime(1600, 1, 1).AddHours(-12 * sign), CivilTime.ToUtc(new DateTime(1600, 1, 1), "LMT", 180 * sign));
        }
    }

    [Fact]
    public void Civil_time_ambiguity_and_offsets()
    {
        var repeated = new DateTime(2026, 10, 25, 2, 30, 0);
        Assert.True(CivilTime.IsAmbiguous(repeated, "Europe/Madrid"));
        Assert.False(CivilTime.IsAmbiguous(repeated.AddHours(2), "Europe/Madrid"));
        Assert.False(CivilTime.IsAmbiguous(repeated, "LMT"));
        Assert.False(CivilTime.IsAmbiguous(repeated, " "));
        Assert.False(CivilTime.IsAmbiguous(repeated, "Europe/Atlantis"));
        Assert.Equal(TimeSpan.FromHours(2), CivilTime.OffsetAt(new DateTime(2026, 7, 1, 12, 0, 0), "Europe/Madrid"));
        var birth = new BirthData(repeated, "Europe/Madrid", new GeoLocation(40, -3), AmbiguousTimePolicy.PreferDaylightTime);
        Assert.Equal(0, birth.ToUtc().Hour);
        Assert.Equal(1, birth.ToUtc(AmbiguousTimePolicy.PreferStandardTime).Hour);
        Assert.Throws<ArgumentException>(() => new BirthData(repeated, " ", new GeoLocation(40, -3)));
    }

    [Fact]
    public void Houses_index_and_opposite_angles()
    {
        HouseCusps h = _eph.CalculateHouses(2451545, new GeoLocation(40, -3), HouseSystem.Placidus, ZodiacSettings.Tropical);
        Assert.Throws<ArgumentOutOfRangeException>(() => h[0]);
        Assert.Throws<ArgumentOutOfRangeException>(() => h[13]);
        Assert.Equal(180, AngleMath.Separation(h.Ascendant, h.Descendant), 9);
        Assert.Equal(180, AngleMath.Separation(h.Midheaven, h.ImumCoeli), 9);
        for (int i = 1; i <= 12; i++) Assert.Equal(i, h.HouseOf(h[i]));
    }

    [Fact]
    public void Dignities_of_every_body_in_every_sign()
    {
        // Domicilio, exaltación, exilio, caída y peregrino (.) de Aries a Piscis, escritos aparte del código.
        (CelestialBody Body, string Row)[] table =
        [
            (CelestialBody.Sun, "E...D.F...X."), (CelestialBody.Moon, ".E.D...F.X.."), (CelestialBody.Mercury, "..D..D..X..X"),
            (CelestialBody.Venus, "XD...FDX...E"), (CelestialBody.Mars, "DX.F..XD.E.."), (CelestialBody.Jupiter, "..XE.X..DF.D"),
            (CelestialBody.Saturn, "F..XX.E..DD."), (CelestialBody.Uranus, "....X.....D."), (CelestialBody.Neptune, ".....X.....D"),
            (CelestialBody.Pluto, ".X.....D...."), (CelestialBody.TrueNode, "............"),
        ];
        foreach ((CelestialBody body, string row) in table)
        {
            string actual = string.Concat(Enumerable.Range(0, 12).Select(s => Dignities.Of(body, (ZodiacSign)s) switch
            {
                EssentialDignity.Domicile => 'D', EssentialDignity.Exaltation => 'E', EssentialDignity.Detriment => 'X',
                EssentialDignity.Fall => 'F', _ => '.',
            }));
            Assert.Equal(row, actual);
        }
    }

    [Fact]
    public void Zodiac_equality_ignores_the_ayanamsa_only_when_tropical()
    {
        var tropical = new ZodiacSettings(ZodiacMode.Tropical, Ayanamsa.Raman);
        ZodiacSettings lahiri = ZodiacSettings.Sidereal(Ayanamsa.Lahiri), raman = ZodiacSettings.Sidereal(Ayanamsa.Raman);
        Assert.True(tropical == ZodiacSettings.Tropical && tropical.GetHashCode() == ZodiacSettings.Tropical.GetHashCode());
        Assert.True(lahiri != raman && lahiri.GetHashCode() != raman.GetHashCode());
        Assert.False(lahiri != ZodiacSettings.Sidereal(Ayanamsa.Lahiri));
        Assert.False(lahiri.Equals(tropical));
    }

    [Theory]
    [InlineData(ZodiacSign.Aries, 0.0)]
    [InlineData(ZodiacSign.Taurus, 30.0)]
    [InlineData(ZodiacSign.Pisces, 359.999)]
    [InlineData(ZodiacSign.Pisces, -0.001)]
    [InlineData(ZodiacSign.Libra, 555.0)]
    public void Sign_of_a_longitude(ZodiacSign sign, double longitude) => Assert.Equal(sign, AngleMath.SignOf(longitude));

    [Fact]
    public void Aspect_orb_limit_is_included_and_a_full_buffer_stops()
    {
        static BodyPosition At(CelestialBody body, double longitude, double speed) => new(body, longitude, 0, 1, speed, 0);
        BodyPosition a = At(CelestialBody.Sun, 0, 1), b = At(CelestialBody.Mars, 8, 0.5), c = At(CelestialBody.Venus, 8.0001, 1.2);
        Assert.True(AspectCalculator.TryFind(a, b, AspectDefinition.Major, out Aspect limit));
        Assert.Equal(0, limit.Exactness);
        Assert.False(AspectCalculator.TryFind(a, c, AspectDefinition.Major, out _));

        // A la misma longitud, el orbe es 0 y el aspecto es separativo.
        Assert.True(AspectCalculator.TryFind(a, At(CelestialBody.Moon, 0, 13), AspectDefinition.Major, out Aspect exact));
        Assert.False(exact.IsApplying);
        Assert.Equal(1, exact.Exactness);

        BodyPosition[] many = [a, At(CelestialBody.Moon, 1, 13), At(CelestialBody.Mars, 2, 0.5), At(CelestialBody.Venus, 60, 1)];
        var two = new Aspect[2];
        Assert.Equal(2, AspectCalculator.FindWithin(many, AspectDefinition.Major, two));
        Assert.Equal(6, AspectCalculator.FindWithin(many, AspectDefinition.Major, new Aspect[10]));
        Assert.Equal(0, AspectCalculator.FindWithin(many, AspectDefinition.Major, []));
    }

    [Fact]
    public void Solar_proximity_limits()
    {
        static SolarProximity At(double distance) =>
            Dignities.SolarProximityOf(new BodyPosition(CelestialBody.Moon, distance, 0, 1, 13, 0), 0);
        Assert.Equal(SolarProximity.Cazimi, At(0.2833));
        Assert.Equal(SolarProximity.Combust, At(0.2834));
        Assert.Equal(SolarProximity.Combust, At(8.5));
        Assert.Equal(SolarProximity.None, At(8.50001));
    }

    [Theory]
    [InlineData(0.0, "+00°00'00\"")]
    [InlineData(-0.0001, "+00°00'00\"")]
    [InlineData(-0.5, "-00°30'00\"")]
    [InlineData(10.0, "+10°00'00\"")]
    [InlineData(99.99999, "+100°00'00\"")]
    [InlineData(123.5, "+123°30'00\"")]
    public void Signed_angles_text(double degrees, string expected)
    {
        Span<char> buffer = stackalloc char[16];
        Assert.Equal(expected, new string(buffer[..Dms.FormatSigned(degrees, buffer)]));
    }

    [Theory]
    [InlineData(1500, 0, 1)]
    [InlineData(1500, 13, 1)]
    [InlineData(1500, 1, 0)]
    [InlineData(1500, 1, 32)]
    [InlineData(1500, 4, 31)]
    [InlineData(1501, 2, 29)]
    public void Impossible_julian_calendar_dates_are_rejected(int year, int month, int day) =>
        Assert.Throws<ArgumentOutOfRangeException>(() => JulianDate.JulianCalendarToGregorian(year, month, day));

    [Fact]
    public void Julian_calendar_limits_are_accepted()
    {
        Assert.Equal(new DateTime(1500, 3, 10), JulianDate.JulianCalendarToGregorian(1500, 2, 29));
        Assert.Equal(new DateTime(1501, 1, 10), JulianDate.JulianCalendarToGregorian(1500, 12, 31));
        Assert.Equal(new DateTime(1500, 1, 10), JulianDate.JulianCalendarToGregorian(1500, 1, 1));
    }

    [Fact]
    public void Glyph_spreading_edge_sizes()
    {
        Assert.Throws<ArgumentException>(() => AngularSpread.Spread(new double[3], 5, new double[2], new int[3]));
        Assert.Throws<ArgumentException>(() => AngularSpread.Spread(new double[3], 5, new double[3], new int[2]));
        AngularSpread.Spread([], 5, [], []);
        var one = new double[1];
        AngularSpread.Spread([725.0], 5, one, new int[1]);
        Assert.Equal(5, AngleMath.Normalize360(one[0]), 9);

        // Más ángulos de los que caben con ese hueco: se reparten por igual.
        const int n = 20;
        var result = new double[n + 3];
        AngularSpread.Spread(Enumerable.Range(0, n).Select(i => 10 + i * 0.01).ToArray(), 40, result, new int[n + 3]);
        double[] sorted = result[..n].Select(AngleMath.Normalize360).Order().ToArray();
        for (int i = 0; i < n; i++)
            Assert.InRange(AngleMath.Normalize360(sorted[(i + 1) % n] - sorted[i]), 17.9, 18.1);

        // Por encima de 64 usa un búfer aparte.
        var many = new double[65];
        AngularSpread.Spread(Enumerable.Range(0, 65).Select(i => i * 5.0).ToArray(), 2, many, new int[65]);
        Assert.Equal(Enumerable.Range(0, 65).Select(i => i * 5.0), many);
    }

    [Fact]
    public void Horizon_curve_on_the_equator_is_two_meridians()
    {
        var lat = new double[8];
        var rising = new double[8];
        var setting = new double[8];
        Assert.Equal(2, AstroCartography.HorizonCurve(100, 0, 30, lat, rising, setting));
        Assert.Equal([-90.0, 90.0], lat[..2]);
        Assert.Equal([-20.0, -20.0], rising[..2]);
        Assert.Equal([160.0, 160.0], setting[..2]);
        Assert.Equal(1, AstroCartography.HorizonCurve(100, 0, 30, new double[1], rising, setting));
        // El destino más corto manda, y no se escribe más allá de él.
        Assert.Equal(3, AstroCartography.HorizonCurve(100, 20, 30, lat, new double[3], setting));
        Assert.Equal(3, AstroCartography.HorizonCurve(100, 20, 30, lat, rising, new double[3]));
        Assert.Equal(3, AstroCartography.HorizonCurve(100, -20, 30, new double[3], rising, setting));
        Assert.False(AstroCartography.TryHorizonLongitude(100, 20, 30, 90, true, out _));
    }

    [Fact]
    public void Map_lines_of_each_body_are_its_own()
    {
        CelestialBody[] bodies = [CelestialBody.Sun, CelestialBody.Moon, CelestialBody.Mars];
        var timeline = new SkyTimeline(_eph, new SkyTimelineOptions { Bodies = bodies, AspectBodies = [], HalfSpanDays = 1 });
        timeline.Build(2461000.5);
        var frame = new ChartFrame();
        Assert.True(timeline.TryEvaluate(2461000.5, ZodiacMode.Tropical, frame));
        var lines = new AstroMapLines(bodies.Length);
        Assert.Throws<ArgumentNullException>(() => lines.Compute(null!));
        lines.Compute(frame);
        Assert.Equal(-1, lines.IndexOf(CelestialBody.Pluto));
        Assert.True(lines.LocalSpaceLatitudes(0).IsEmpty && lines.LocalSpaceLongitudes(0).IsEmpty);
        var lat = new double[AstroCartography.MaxCurvePoints];
        var rising = new double[AstroCartography.MaxCurvePoints];
        var setting = new double[AstroCartography.MaxCurvePoints];
        for (int i = 0; i < bodies.Length; i++)
        {
            Assert.Equal(i, lines.IndexOf(bodies[i]));
            int n = AstroCartography.HorizonCurve(lines.RightAscensionAt(i), lines.DeclinationAt(i), lines.SiderealTime, lat, rising, setting);
            Assert.Equal(lat[..n], lines.CurveLatitudes(i).ToArray());
            Assert.Equal(rising[..n], lines.AscendantLongitudes(i).ToArray());
            Assert.Equal(setting[..n], lines.DescendantLongitudes(i).ToArray());
            Assert.Equal(180, AngleMath.Separation(lines.MidheavenLongitude(i), lines.ImumCoeliLongitude(i)), 9);
            Assert.Equal(lines.ImumCoeliLongitude(i), AstroCartography.ImumCoeliLongitude(lines.RightAscensionAt(i), lines.SiderealTime), 9);
            for (int k = 0; k < n; k++)
            {
                // En cada punto el cuerpo está en el horizonte: al este en la línea del ascendente, al oeste en la otra.
                AssertOnHorizon(lines, i, lat[k], rising[k], 90);
                AssertOnHorizon(lines, i, lat[k], setting[k], 270);
            }
        }
    }

    [Fact]
    public void Chart_requests_without_a_place_or_without_utc_are_rejected()
    {
        var calculator = new ChartCalculator(_eph);
        var utc = new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        Assert.Throws<ArgumentException>(() => new ChartRequest(new DateTime(2026, 1, 1)));
        Assert.Throws<ArgumentException>(() => calculator.Calculate(new ChartRequest(utc) { HouseSystem = HouseSystem.Koch }));
        Assert.Throws<ArgumentException>(() => calculator.Calculate(new ChartRequest(utc) { Topocentric = true }));
        Chart chart = calculator.Calculate(new ChartRequest(utc) { Bodies = [CelestialBody.Sun] });
        Assert.False(chart.TryGet(CelestialBody.Moon, out _));
    }

    [Theory]
    [InlineData(2159800.5)]
    [InlineData(2597000.5)]
    public void J2000_projection_holds_at_both_ends_of_the_range(double jd)
    {
        // El cálculo directo proyecta la biblioteca (igual que C); el precálculo, J2000Ecliptic. Cerca de 1200 y de 2400 los
        // términos cuadráticos y cúbicos de la precesión ya cuentan.
        var place = new GeoLocation(40.4, -3.7);
        ZodiacSettings zodiac = ZodiacSettings.Sidereal(Ayanamsa.J2000);
        CelestialBody[] bodies = [CelestialBody.Sun, CelestialBody.Moon, CelestialBody.Pluto];
        var timeline = new SkyTimeline(_eph, new SkyTimelineOptions
        {
            Bodies = bodies, AspectBodies = [], HouseLocation = place, HouseSystem = HouseSystem.Placidus, Ayanamsa = Ayanamsa.J2000, HalfSpanDays = 1,
        });
        timeline.Build(jd);
        var frame = new ChartFrame();
        Assert.True(timeline.TryEvaluate(jd, ZodiacMode.Sidereal, frame));
        for (int i = 0; i < bodies.Length; i++)
        {
            BodyPosition direct = _eph.Calculate(jd, bodies[i], new CalculationOptions(zodiac));
            Arcsec.AngleEqual(direct.Longitude, frame.Positions[i].Longitude, 0.05, bodies[i].ToString());
            Arcsec.ValueEqual(direct.Latitude, frame.Positions[i].Latitude, 0.05, "Latitud " + bodies[i]);
        }

        HouseCusps houses = _eph.CalculateHouses(jd, place, HouseSystem.Placidus, zodiac);
        Arcsec.AngleEqual(houses.Ascendant, frame.Houses.Ascendant, 0.05, "ASC");
        Arcsec.AngleEqual(houses[2], frame.Houses[2], 0.05, "Cúspide II");
    }

    [Fact]
    public void Nearest_body_to_a_star()
    {
        static BodyPosition At(double longitude) => new(CelestialBody.Sun, longitude, 0, 1, 1, 0);
        BodyPosition[] bodies = [At(359.5), At(0.25), At(100), At(1)];
        Assert.Equal(1, StarConjunction.Nearest(bodies, 0, 1, out double orb));
        Assert.Equal(0.25, orb, 9);
        Assert.Equal(2, StarConjunction.Nearest(bodies, 101, 1, out orb)); // el orbe máximo cuenta
        Assert.Equal(1, orb, 9);
        Assert.Equal(0, StarConjunction.Nearest(bodies, 359, 1, out _));
        Assert.Equal(-1, StarConjunction.Nearest(bodies, 200, 1, out orb));
        Assert.True(double.IsNaN(orb));
        Assert.Equal(-1, StarConjunction.Nearest([], 200, 1, out _));
    }

    [Fact]
    public void Star_catalog_is_ordered_by_name_and_brightness()
    {
        FixedStarCatalog c = FixedStarCatalog.Load(Path.Combine(EphemerisFixture.FindEpheDirectory(), "sefstars.txt"));
        string Name(int i) => c[i].Name.Length > 0 ? c[i].Name : c[i].Nomenclature;
        Assert.Equal(Enumerable.Range(0, c.Count).OrderBy(Name, StringComparer.OrdinalIgnoreCase).ThenBy(i => i), c.ByName);
        Assert.Equal(Enumerable.Range(0, c.Count).OrderBy(i => double.IsNaN(c[i].Magnitude) ? 1000 : c[i].Magnitude).ThenBy(i => i), c.ByMagnitude);
        Assert.Equal(-1, c.IndexOf("nada"));
        Assert.Equal(-1, c.IndexOfSwissName("Spica"));
        Assert.Equal(c.IndexOf("alVir"), c.IndexOfSwissName("Spica,alVir"));
    }

    [Fact]
    public void Star_records_with_repeated_designation_are_merged()
    {
        const string tail = ",ICRS,0,0,0,0,0,0,1,1,0,1,";
        FixedStarCatalog c = FixedStarCatalog.Load(new StringReader(
            $"# comentario\n\nUno ,aaAaa{tail}2.5,0,0\nDos,aaAaa{tail}2.5,0,0\nUno,aaAaa{tail}2.5,0,0\n,bbBbb{tail}999,0,0\n"));
        Assert.Equal(2, c.Count);
        Assert.Equal(4, c.RecordCount);
        Assert.Equal(("Uno", "Dos", 2.5), (c[0].Name, c[0].AlternateNames, c[0].Magnitude));
        Assert.Equal(("", ""), (c[1].Name, c[1].AlternateNames));
        Assert.True(double.IsNaN(c[1].Magnitude));
        FormatException error = Assert.Throws<FormatException>(() => FixedStarCatalog.Load(new StringReader($"#\nUno,{tail}2,0,0")));
        Assert.Contains("línea 2", error.Message);
    }

    [Fact]
    public void Eclipse_queries_out_of_range_are_rejected()
    {
        var search = new EclipseSearch(_eph);
        const double start = 2461000;
        Assert.Throws<ArgumentException>(() => search.Find(start, start + 10, false, false, ZodiacSettings.Tropical));
        Assert.Throws<ArgumentException>(() => search.Find(start, start, true, true, ZodiacSettings.Tropical));
        Assert.Throws<ArgumentException>(() => search.Find(double.NaN, start, true, true, ZodiacSettings.Tropical));
        Assert.Throws<ArgumentException>(() => search.Find(start, double.NaN, true, true, ZodiacSettings.Tropical));
        Assert.Throws<ArgumentException>(() => search.Find(start, start + EclipseSearch.MaxSpanDays + 1, true, true, ZodiacSettings.Tropical));

        // Total de 2026-08-12 y lunar de 2026-08-28.
        Eclipse[] found = search.Find(2461260, 2461290, true, true, ZodiacSettings.Tropical);
        Assert.Equal([EclipseKind.Solar, EclipseKind.Lunar], found.Select(e => e.Kind));
        Assert.Throws<ArgumentException>(() => EclipsePath.Compute(_eph, found[1]));
        foreach (double step in new[] { 0, -0.001, 0.011, double.NaN })
            Assert.Throws<ArgumentOutOfRangeException>(() => EclipsePath.Compute(_eph, found[0], step));
        EclipsePath path = EclipsePath.Compute(_eph, found[0], 0.01);
        Assert.True(path.Count > 2);
        for (int i = 1; i < path.Count; i++) Assert.True(path.Times[i] > path.Times[i - 1]);
        // El eje sale de la Tierra poco antes que el borde de la umbra.
        Assert.InRange(path.Times[^1], found[0].TotalEndJd - 0.003, found[0].TotalEndJd);
    }

    [Fact]
    public void Csv_rejects_bad_rows_and_writes_missing_values_empty()
    {
        Assert.Throws<ArgumentException>(() => new CsvTable());
        Assert.Throws<ArgumentException>(() => new CsvTable("a", "b").AddRow("1"));
        Assert.Equal("", CsvTable.Number(double.NaN));
        Assert.Equal("", CsvTable.Number(double.NaN, 2));
        Assert.Equal("1.50", CsvTable.Number(1.5, 2));
        var table = new CsvTable("a", "b");
        table.AddRow(null!, ",x");
        Assert.EndsWith(",\",x\"\r\n", table.ToString());
    }

    [Fact]
    public void Settings_numbers_out_of_int_range_use_the_fallback()
    {
        SettingsFile s = SettingsFile.Parse(new StringReader("a=1\n[settings]\n[otra]\nb=2\n"));
        Assert.Equal(7, s.GetInt32("a", 7));
        Assert.Equal(7, s.GetInt32("b", 7));
        foreach (long value in new[] { int.MinValue, int.MaxValue, int.MinValue - 1L, int.MaxValue + 1L })
        {
            s.Set("n", value);
            var writer = new StringWriter();
            s.WriteTo(writer);
            Assert.Equal(value is >= int.MinValue and <= int.MaxValue ? (int)value : 7,
                SettingsFile.Parse(new StringReader(writer.ToString())).GetInt32("n", 7));
        }

        foreach (string bad in new[] { "a\"b", "a\\b", "a\nb" }) Assert.Throws<ArgumentException>(() => s.Set("t", bad));
    }

    [Fact]
    public void Transits_use_the_zodiac_of_the_natal_chart()
    {
        var utc = new DateTime(2026, 5, 5, 0, 0, 0, DateTimeKind.Utc);
        var personal = new PersonalModule(new ChartCalculator(_eph));
        var birth = new BirthData(new DateTime(2001, 1, 1, 21, 0, 0), "Europe/Madrid", new GeoLocation(40.4, -3.7));
        ZodiacSettings lahiri = ZodiacSettings.Sidereal(Ayanamsa.Lahiri);
        Transits transits = personal.Transits(personal.Natal(birth, HouseSystem.Placidus, lahiri), utc);
        BodyPosition sun = _eph.Calculate(_eph.UtcToJulianDayUt(utc), CelestialBody.Sun, new CalculationOptions(lahiri));
        Assert.True(transits.Sky.TryGet(CelestialBody.Sun, out ChartPoint point));
        Assert.Equal(sun.Longitude, point.Position.Longitude, 9);
    }

    [Fact]
    public void Chart_aspects_are_complete()
    {
        for (int month = 0; month < 60; month++)
        {
            var request = new ChartRequest(new DateTime(2020, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddMonths(month));
            Chart chart = new ChartCalculator(_eph).Calculate(request);
            double[] lon = request.AspectBodies.Select(b => chart.TryGet(b, out ChartPoint p) ? p.Position.Longitude : throw new InvalidOperationException()).ToArray();
            int expected = 0;
            for (int i = 0; i < lon.Length; i++)
                for (int j = i + 1; j < lon.Length; j++)
                    if (request.Aspects.Any(a => Math.Abs(AngleMath.Separation(lon[i], lon[j]) - a.Angle) <= a.MaxOrb)) expected++;
            Assert.Equal(expected, chart.Aspects.Length);
        }
    }

    [Fact]
    public void Unknown_star_is_reported_as_unavailable()
    {
        Chart chart = new ChartCalculator(_eph).Calculate(
            new ChartRequest(new DateTime(2026, 1, 1, 0, 0, 0, DateTimeKind.Utc)) { FixedStars = ["Inexistente"] });
        Assert.Single(chart.Unavailable);
        Assert.Empty(chart.FixedStars);
    }

    [Fact]
    public void A_disposed_service_rejects_every_query()
    {
        var service = new EphemerisService(EphemerisFixture.FindEpheDirectory());
        service.Dispose();
        service.Dispose();
        var options = new CalculationOptions(ZodiacSettings.Tropical);
        var place = new GeoLocation(40, -3);
        const double jd = 2451545;
        Action[] queries =
        [
            () => service.UtcToJulianDayUt(DateTime.UnixEpoch), () => service.JulianDay(2000, 1, 1, 0), () => service.SiderealTime(jd),
            () => service.Calculate(jd, CelestialBody.Sun, options), () => service.GetAyanamsa(jd, Ayanamsa.Lahiri),
            () => service.CalculateHouses(jd, place, HouseSystem.Koch, ZodiacSettings.Tropical),
            () => service.TryCalculateFixedStar(jd, "Spica", ZodiacSettings.Tropical, out _, out _),
        ];
        Assert.All(queries, q => Assert.Throws<ObjectDisposedException>(q));
    }

    [Fact]
    public void Answers_do_not_depend_on_the_epoch_or_zodiac_asked_before()
    {
        // Cada consulta, en un servicio recién abierto y en uno que acaba de responder otra de otra época, zodiaco u observador.
        double[] epochs = [2200000.5, 2451545, 2590000.5];
        var place = new GeoLocation(40, -3);
        foreach (double jd in epochs)
        {
            using var fresh = new EphemerisService(EphemerisFixture.FindEpheDirectory());
            BodyPosition moon = fresh.Calculate(jd, CelestialBody.Moon, new CalculationOptions(ZodiacSettings.Sidereal(Ayanamsa.TruePushya)));
            Assert.True(fresh.TryCalculateFixedStar(jd, "Regulus", ZodiacSettings.Tropical, out FixedStarPosition star, out _));
            HouseCusps houses = fresh.CalculateHouses(jd, place, HouseSystem.Koch, ZodiacSettings.Sidereal(Ayanamsa.TruePushya));
            foreach (double before in epochs)
            {
                void Disturb() => _eph.Calculate(before, CelestialBody.Pluto, new CalculationOptions(ZodiacSettings.Sidereal(Ayanamsa.Raman), place));
                Disturb();
                BodyPosition m = _eph.Calculate(jd, CelestialBody.Moon, new CalculationOptions(ZodiacSettings.Sidereal(Ayanamsa.TruePushya)));
                Arcsec.AngleEqual(moon.Longitude, m.Longitude, 0.001, "Luna");
                Disturb();
                Assert.True(_eph.TryCalculateFixedStar(jd, "Regulus", ZodiacSettings.Tropical, out FixedStarPosition s, out _));
                Arcsec.AngleEqual(star.Longitude, s.Longitude, 0.001, "Régulo");
                Disturb();
                HouseCusps h = _eph.CalculateHouses(jd, place, HouseSystem.Koch, ZodiacSettings.Sidereal(Ayanamsa.TruePushya));
                Arcsec.AngleEqual(houses.Ascendant, h.Ascendant, 0.001, "ASC");
            }
        }

        Assert.Throws<ArgumentException>(() => _eph.TryCalculateFixedStar(2451545, " ", ZodiacSettings.Tropical, out _, out _));
    }

    [Fact]
    public void Positions_cross_the_1800_file_change_in_any_order()
    {
        // El oráculo es el propio servicio recién abierto para cada instante (comparado con C en DifferentialReferenceTests).
        const double change = 2378496.5;
        CelestialBody[] bodies = [CelestialBody.Moon, CelestialBody.Mars, CelestialBody.Jupiter, CelestialBody.Pluto];
        var options = new CalculationOptions(ZodiacSettings.Tropical);
        double[] offsets = [0.3, -0.3, 0, 1.5, -1.5, 0.9, -0.9, 0.001, -0.001, 40, -40];
        using var used = new EphemerisService(EphemerisFixture.FindEpheDirectory());
        foreach (double offset in offsets)
        {
            using var fresh = new EphemerisService(EphemerisFixture.FindEpheDirectory());
            foreach (CelestialBody body in bodies)
            {
                BodyPosition expected = fresh.Calculate(change + offset, body, options);
                BodyPosition actual = used.Calculate(change + offset, body, options);
                Arcsec.AngleEqual(expected.Longitude, actual.Longitude, 0.05, $"{body} a {offset} días de 1800");
                Arcsec.ValueEqual(expected.Declination, actual.Declination, 0.05, $"{body} a {offset} días de 1800");
            }
        }
    }

    [Fact]
    public void Missing_ephemeris_files_are_an_error_at_startup()
    {
        string folder = Path.Combine(Path.GetTempPath(), "polarisdelta-" + Guid.NewGuid().ToString("N"));
        Assert.Throws<DirectoryNotFoundException>(() => new EphemerisService(folder));
        Assert.Throws<ArgumentException>(() => new EphemerisService(" "));
        Directory.CreateDirectory(folder);
        try
        {
            Assert.Throws<EphemerisException>(() => new EphemerisService(folder));
            File.WriteAllText(Path.Combine(folder, "sepl_18.se1"), "");
            Assert.Throws<EphemerisException>(() => new EphemerisService(folder));
        }
        finally
        {
            Directory.Delete(folder, true);
        }
    }

    private static void AssertOnHorizon(AstroMapLines lines, int body, double latitude, double longitude, double side)
    {
        double azimuth = LocalSpace.Azimuth(lines.RightAscensionAt(body), lines.DeclinationAt(body), lines.SiderealTime,
            latitude, longitude, out double altitude);
        Assert.Equal(0, altitude, 6);
        // En los extremos circumpolares toca el horizonte justo en el norte o el sur.
        Assert.True(AngleMath.Separation(azimuth, side) < 90.0001, $"{latitude} {longitude}: acimut {azimuth}");
    }
}
