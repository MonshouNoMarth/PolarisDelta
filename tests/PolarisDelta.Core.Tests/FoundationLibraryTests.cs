using System;
using System.IO;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Cycles;
using PolarisDelta.Core.Geo;
using PolarisDelta.Core.Modules;
using PolarisDelta.Core.Mundane;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>Biblioteca de cartas fundacionales del repositorio (<c>data/mundane/foundations.tsv</c>).</summary>
[Collection(EphemerisCollection.Name)]
public sealed class FoundationLibraryTests : IClassFixture<PlaceCatalogFixture>
{
    private readonly ChartCalculator _calc;
    private readonly PlaceCatalog _catalog;

    public FoundationLibraryTests(EphemerisFixture ephemeris, PlaceCatalogFixture places)
    {
        _calc = new ChartCalculator(ephemeris.Service);
        _catalog = places.Catalog;
    }

    internal static FoundationLibrary LoadRepositoryLibrary()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string path = Path.Combine(dir.FullName, "data", "mundane", "foundations.tsv");
            if (!File.Exists(path)) continue;
            using var reader = new StreamReader(path);
            return FoundationLibrary.Load(reader);
        }

        throw new FileNotFoundException("No se encontró data/mundane/foundations.tsv en el repositorio.");
    }

    [Fact]
    public void Every_foundation_matches_its_place_in_the_catalog()
    {
        FoundationLibrary library = LoadRepositoryLibrary();
        Assert.InRange(library.All.Count, 30, 60);
        foreach (FoundationChart c in library.All)
        {
            int index = _catalog.IndexOfGeonameId(c.GeonameId);
            Assert.True(index >= 0, c.Key + ": GeoNames " + c.GeonameId + " no está en el catálogo");
            PlaceEntry place = _catalog[index];
            Assert.Equal(place.CountryCode, c.CountryCode);
            Assert.Equal(place.Name, c.PlaceName);
            Assert.Equal(place.Latitude, c.Latitude, 5);
            Assert.Equal(place.Longitude, c.Longitude, 5);
            Assert.True(_catalog.IndexOfCountry(c.CountryCode) >= 0, c.Key + ": país sin entrada");
            Assert.Null(c.ToSavedChart().Validate());
        }
    }

    [Fact]
    public void Julian_document_date_is_converted_and_noon_is_local_mean_time()
    {
        FoundationLibrary library = LoadRepositoryLibrary();
        FoundationChart union = Assert.IsType<FoundationChart>(library.Find("gb-1707"));
        Assert.True(union.JulianCalendar);
        Assert.Equal(new DateOnly(1707, 5, 1), union.DocumentDate);
        Assert.Equal(new DateOnly(1707, 5, 12), union.Date);
        // Londres −0,12574°: mediodía local medio = 12:00:30,18 UT.
        Assert.Equal(new DateTime(1707, 5, 12, 12, 0, 30, 178, DateTimeKind.Utc), union.ToUtc(), TimeSpan.FromMilliseconds(1));

        FoundationChart[] spain = library.ForCountry("es");
        Assert.Equal(["es-1812", "es-1978"], Array.ConvertAll(spain, c => c.Key));
        Assert.Empty(library.ForCountry("XX"));
    }

    [Fact]
    public void Malformed_lines_report_their_number()
    {
        const string header = "# comentario\n\n";
        var bad = new StringReader(header + "k\tES\t1812-03-19\tX\t1\tCádiz\t36.5\t-6.3\tE\tD\n");
        Assert.Contains("línea 3", Assert.Throws<FormatException>(() => FoundationLibrary.Load(bad)).Message);
        var twice = new StringReader("k\tES\t1812-03-19\tG\t1\tC\t36.5\t-6.3\tE\tD\nk\tES\t1813-03-19\tG\t1\tC\t36.5\t-6.3\tE\tD\n");
        Assert.Contains("repetida", Assert.Throws<FormatException>(() => FoundationLibrary.Load(twice)).Message);
        var early = new StringReader("k\tES\t1100-01-01\tG\t1\tC\t36.5\t-6.3\tE\tD\n");
        Assert.Throws<FormatException>(() => FoundationLibrary.Load(early));
    }

    /// <summary>
    /// Cada carta de la biblioteca, por el mismo camino que la interfaz (hora local media → UTC → carta natal), frente
    /// a Swiss Ephemeris C 2.10.03: Sol a Plutón en tropical y Lahiri, ASC y MC Placidus.
    /// </summary>
    [Fact]
    public void Charts_match_swiss_ephemeris_reference()
    {
        FoundationLibrary library = LoadRepositoryLibrary();
        Assert.Equal(library.All.Count, FoundationReferenceData.Cases.Length);
        var personal = new PersonalModule(_calc);
        double worst = 0;
        foreach (var r in FoundationReferenceData.Cases)
        {
            FoundationChart c = Assert.IsType<FoundationChart>(library.Find(r.Key));
            BirthData birth = c.ToSavedChart().ToBirthData();
            Chart tropical = personal.Natal(birth, HouseSystem.Placidus, ZodiacSettings.Tropical);
            Chart lahiri = personal.Natal(birth, HouseSystem.Placidus, ZodiacSettings.Sidereal(Ayanamsa.Lahiri));
            Assert.Equal(r.JulianDayUt, tropical.JulianDayUt, 1e-7); // < 0,01 s
            for (int i = 0; i < 10; i++)
            {
                var body = (CelestialBody)i;
                Assert.True(tropical.TryGet(body, out ChartPoint t), r.Key + " " + body);
                Assert.True(lahiri.TryGet(body, out ChartPoint s), r.Key + " " + body);
                Arcsec.AngleEqual(r.Tropical[i], t.Position.Longitude, 1, r.Key + " " + body);
                Arcsec.AngleEqual(r.Lahiri[i], s.Position.Longitude, 1, r.Key + " " + body + " Lahiri");
                worst = Math.Max(worst, Math.Abs(AngleMath.Normalize180(t.Position.Longitude - r.Tropical[i])) * 3600);
            }

            HouseCusps h = Assert.NotNull(tropical.Houses);
            Arcsec.AngleEqual(r.Ascendant, h.Ascendant, 1, r.Key + " ASC");
            Arcsec.AngleEqual(r.Midheaven, h.Midheaven, 1, r.Key + " MC");
        }

        Assert.InRange(worst, 0, 1);
        Console.WriteLine($"Cartas fundacionales: máx. {worst:F3}\" tropical");
    }

    /// <summary>
    /// Ciclos de la vista Ciclos de País: tránsitos sobre una carta fundacional (retorno de Plutón de EE. UU. 2022 y
    /// Saturno sobre el Sol de la Constitución de 1978) frente a un barrido independiente con Swiss Ephemeris C.
    /// </summary>
    [Fact]
    public void Cycles_over_foundation_charts_match_swiss_ephemeris_reference()
    {
        FoundationLibrary library = LoadRepositoryLibrary();
        var search = new CycleSearch(_calc.Ephemeris);
        foreach (var c in FoundationReferenceData.Cycles)
        {
            FoundationChart chart = Assert.IsType<FoundationChart>(library.Find(c.Key));
            Chart natal = new PersonalModule(_calc).Natal(chart.ToSavedChart().ToBirthData(), HouseSystem.Placidus,
                ZodiacSettings.Tropical);
            var aspects = new System.Collections.Generic.List<AspectType>();
            foreach (double a in c.Angles)
            {
                AspectType t = a switch { 0 => AspectType.Conjunction, 180 => AspectType.Opposition, _ => AspectType.Square };
                if (!aspects.Contains(t)) aspects.Add(t);
            }

            CycleSearchResult result = search.Run(new CycleQuery
            {
                TransitBodies = [(CelestialBody)c.Transit],
                NatalBodies = [(CelestialBody)c.Natal],
                NatalJulianDayUt = natal.JulianDayUt,
                Aspects = aspects.ToArray(),
                StartJd = c.StartJd,
                EndJd = c.EndJd,
                Zodiac = ZodiacSettings.Tropical,
            });

            Assert.Equal(c.Events.Length, result.Events.Length);
            for (int i = 0; i < c.Events.Length; i++)
            {
                CycleEvent e = result.Events[i];
                Assert.Equal(c.Events[i].Angle, e.PhaseAngle);
                double arcsec = Math.Abs(e.JulianDayUt - c.Events[i].Jd) * Math.Abs(e.RelativeSpeed) * 3600;
                Assert.True(arcsec < 1.0, $"{c.Name} #{i}: {arcsec:F3}\"");
            }
        }
    }
}
