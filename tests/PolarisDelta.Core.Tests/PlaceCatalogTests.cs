using System;
using System.IO;
using PolarisDelta.Core.Geo;
using Xunit;

namespace PolarisDelta.Core.Tests;

/// <summary>Catálogo real del repositorio (<c>data/geo</c>), cargado una vez.</summary>
public sealed class PlaceCatalogFixture
{
    public PlaceCatalogFixture()
    {
        string dir = FindGeoDirectory();
        using FileStream cities = File.OpenRead(Path.Combine(dir, "cities.tsv.gz"));
        using FileStream countries = File.OpenRead(Path.Combine(dir, "countries.tsv"));
        Catalog = PlaceCatalog.Load(cities, countries);
    }

    public PlaceCatalog Catalog { get; }

    private static string FindGeoDirectory()
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string candidate = Path.Combine(dir.FullName, "data", "geo");
            if (File.Exists(Path.Combine(candidate, "cities.tsv.gz"))) return candidate;
        }

        throw new DirectoryNotFoundException("No se encontró data/geo en el repositorio.");
    }
}

public sealed class PlaceCatalogTests(PlaceCatalogFixture fixture) : IClassFixture<PlaceCatalogFixture>
{
    private readonly PlaceCatalog _catalog = fixture.Catalog;

    [Fact]
    public void Loads_full_dataset()
    {
        // Fichero principal: localidades de GeoNames con población conocida (> 0) y las capitales (PPLC).
        Assert.InRange(_catalog.Count, 450_000, 550_000);
        Assert.InRange(_catalog.Countries.Length, 230, 260);
    }

    [Fact]
    public void Small_towns_and_national_capitals_are_included()
    {
        // Nea Epidavros (871 hab.) no estaba en el catálogo de ≥ 1000 habitantes.
        Span<int> results = new int[64];
        int n = _catalog.Search("Nea Epidavros", results);
        Assert.True(n > 0);
        Assert.Equal("GR", _catalog[results[0]].CountryCode);
        // La capital es la PPLC de GeoNames: Nueva Delhi (no Delhi) y Brasilia (no São Paulo).
        Assert.Equal("New Delhi", _catalog[_catalog.Countries[_catalog.IndexOfCountry("IN")].CapitalIndex].Name);
        Assert.Equal("Brasília", _catalog[_catalog.Countries[_catalog.IndexOfCountry("BR")].CapitalIndex].Name);
    }

    [Fact]
    public void Map_click_picks_the_most_populous_place_nearby()
    {
        // Pulsar cerca del centro de Madrid (unos km al norte) elige Madrid, no un barrio o pueblo más próximo.
        PlaceEntry madrid = _catalog[_catalog.PickNear(40.47, -3.70, 30)];
        Assert.Equal("Madrid", madrid.Name);
        // En medio del océano no hay nada a 30 km: se devuelve el núcleo más cercano (aquí, en las Azores).
        PlaceEntry ocean = _catalog[_catalog.PickNear(38.0, -27.5, 30)];
        Assert.Equal("PT", ocean.CountryCode);
        Assert.Equal(0, PlaceCatalog.DistanceKm(10, 20, 10, 20), 9);
        // Un grado de meridiano ≈ 111,19 km sobre la esfera de 6371 km.
        Assert.Equal(111.19, PlaceCatalog.DistanceKm(0, 0, 1, 0), 2);
    }

    [Fact]
    public void Map_click_matches_an_exhaustive_distance_scan()
    {
        // Costa, interior, océano, polos y los dos lados del antimeridiano, con radios de mapa ampliado y entero.
        (double Lat, double Lon)[] points =
            [(40.47, -3.70), (18.7, -28.5), (-18.7, -28.5), (0, -140), (-17, 179.9), (-17, -179.9), (89, 10), (-89, 0), (35, 139)];
        foreach ((double lat, double lon) in points)
        {
            foreach (double radius in new[] { 5.0, 60.0, 500.0 })
            {
                int best = -1, nearest = -1;
                double nearestKm = double.MaxValue;
                for (int i = 0; i < _catalog.Count; i++)
                {
                    double km = PlaceCatalog.DistanceKm(lat, lon, _catalog[i].Latitude, _catalog[i].Longitude);
                    if (km < nearestKm) (nearestKm, nearest) = (km, i);
                    if (km <= radius && (best < 0 || _catalog[i].Population > _catalog[best].Population)) best = i;
                }

                Assert.Equal(best >= 0 ? best : nearest, _catalog.PickNear(lat, lon, radius));
            }
        }
    }

    [Fact]
    public void Search_ignores_accents_and_case()
    {
        PlaceEntry first = First("MALAGA");
        Assert.Equal("Málaga", first.Name);
        Assert.Equal("ES", first.CountryCode);
        Assert.Equal("Europe/Madrid", first.TimeZoneId);
        Assert.Equal(36.72016, first.Latitude, 4);
        Assert.Equal(-4.42034, first.Longitude, 4);
    }

    [Fact]
    public void Prefix_matches_rank_by_population()
    {
        Assert.Equal("Madrid", First("mad").Name); // antes que Mád (Hungría), coincidencia exacta pero pequeña
        PlaceEntry first = First("madrid");
        Assert.Equal("ES", first.CountryCode);
        Assert.Equal(40.4165, first.Latitude, 3);
        Assert.Equal(-3.70256, first.Longitude, 3);
    }

    [Fact]
    public void Country_filter_after_comma_by_spanish_name_or_code()
    {
        Assert.Equal("VE", First("valencia, venezuela").CountryCode);
        Assert.Equal("ES", First("valencia, españa").CountryCode);
        Assert.Equal("America/Caracas", First("valencia, ve").TimeZoneId);
    }

    [Fact]
    public void Spanish_exonyms_find_big_cities()
    {
        PlaceEntry london = First("londres");
        Assert.Equal("London", london.Name);
        Assert.Equal("Europe/London", london.TimeZoneId);
        Assert.Equal("America/New_York", First("nueva york").TimeZoneId);
    }

    [Fact]
    public void Ligatures_and_special_letters_are_folded()
    {
        Assert.Equal("PL", First("lodz").CountryCode);
        Assert.Equal("lodz", PlaceCatalog.Normalize("Łódź"));
        Assert.Equal("strasse", PlaceCatalog.Normalize(" Straße "));
    }

    [Fact]
    public void Every_place_has_a_resolvable_iana_zone()
    {
        var zones = new System.Collections.Generic.HashSet<string>(StringComparer.Ordinal);
        for (int i = 0; i < _catalog.Count; i++) zones.Add(_catalog[i].TimeZoneId);
        foreach (string zone in zones)
            Assert.NotNull(TimeZoneInfo.FindSystemTimeZoneById(zone));
    }

    [Fact]
    public void Countries_have_spanish_names_and_capitals()
    {
        int spain = _catalog.IndexOfCountry("ES");
        Assert.True(spain >= 0);
        CountryEntry es = _catalog.Countries[spain];
        Assert.Equal("España", es.Name);
        Assert.Equal("Madrid", _catalog[es.CapitalIndex].Name);
        Assert.Equal("Alemania", _catalog.CountryName("DE"));
        Assert.Equal("Berlin", _catalog[_catalog.Countries[_catalog.IndexOfCountry("DE")].CapitalIndex].Name);
    }

    [Fact]
    public void Country_search_by_prefix_contains_and_code()
    {
        Span<int> results = stackalloc int[16];
        int n = _catalog.SearchCountries("espa", results);
        Assert.True(n >= 1);
        Assert.Equal("ES", _catalog.Countries[results[0]].Code);
        n = _catalog.SearchCountries("unidos", results);
        Assert.Contains("US", Codes(results[..n]));
        n = _catalog.SearchCountries("MX", results);
        Assert.Equal("MX", _catalog.Countries[results[0]].Code);
    }

    [Fact]
    public void Search_returns_all_matches_beyond_the_old_eighty_result_limit()
    {
        int[] results = new int[_catalog.Count];
        int count = _catalog.Search("san", results);

        Assert.True(count > 80, $"Se esperaban más de 80 coincidencias para «san», pero hubo {count}.");
        for (int i = 0; i < count; i++)
            for (int j = i + 1; j < count; j++)
                Assert.NotEqual(results[i], results[j]);
    }

    [Fact]
    public void Search_returns_nothing_for_unknown_or_empty_text()
    {
        Span<int> results = stackalloc int[10];
        Assert.Equal(0, _catalog.Search("zzzqqqxxx", results));
        Assert.Equal(0, _catalog.Search("   ", results));
    }

    [Fact]
    public void Describe_and_geoname_lookup_round_trip()
    {
        Span<int> results = stackalloc int[4];
        Assert.True(_catalog.Search("sevilla", results) > 0);
        int index = results[0];
        Assert.Equal("Sevilla · España", _catalog.Describe(index));
        Assert.Equal(index, _catalog.IndexOfGeonameId(_catalog[index].GeonameId));
    }

    [Fact]
    public void Search_groups_by_relevance_then_population_and_honours_the_limit()
    {
        // Filas por población descendente, como las genera tools/build_places.py.
        const string cities =
            "1\tNueva Santa Ana\tES\t40\t-3\t9000\tEurope/Madrid\t\n" + // inicio de otra palabra (grupo 2)
            "2\tSantander\tES\t43\t-3\t8000\tEurope/Madrid\t\n" +       // prefijo (grupo 0)
            "3\tVillasanta\tES\t42\t-3\t7000\tEurope/Madrid\t\n" +      // contenido (grupo 3)
            "4\tAlfa\tES\t41\t-3\t6000\tEurope/Madrid\tSantaria\n" +    // prefijo de exónimo (grupo 1)
            "5\tSanta Pola\tES\t38\t-0.5\t5000\tEurope/Madrid\t\n";     // prefijo (grupo 0)
        const string countries = "ES\tEspaña\t2\n";
        PlaceCatalog catalog = PlaceCatalog.Parse(new StringReader(cities), new StringReader(countries));

        int[] all = new int[catalog.Count];
        int n = catalog.Search("santa", all);
        int[] ids = new int[n];
        for (int i = 0; i < n; i++) ids[i] = catalog[all[i]].GeonameId;
        Assert.Equal([2, 5, 4, 1, 3], ids);

        int[] two = new int[2];
        Assert.Equal(2, catalog.Search("santa", two));
        Assert.Equal([2, 5], [catalog[two[0]].GeonameId, catalog[two[1]].GeonameId]);
    }

    private PlaceEntry First(string query)
    {
        int[] results = new int[_catalog.Count];
        int n = _catalog.Search(query, results);
        Assert.True(n > 0, $"Sin resultados para «{query}».");
        return _catalog[results[0]];
    }

    private string[] Codes(ReadOnlySpan<int> indices)
    {
        var codes = new string[indices.Length];
        for (int i = 0; i < indices.Length; i++) codes[i] = _catalog.Countries[indices[i]].Code;
        return codes;
    }
}

/// <summary>Catálogo completo (principal y fragmentos <c>cities-extra-N.tsv.gz</c>), cargado una vez.</summary>
public sealed class FullPlaceCatalogFixture
{
    public FullPlaceCatalogFixture()
    {
        string dir = Path.GetDirectoryName(FindFile("cities.tsv.gz"))!;
        var streams = new System.Collections.Generic.List<Stream> { File.OpenRead(Path.Combine(dir, "cities.tsv.gz")) };
        for (int n = 1; File.Exists(Path.Combine(dir, $"cities-extra-{n}.tsv.gz")); n++)
            streams.Add(File.OpenRead(Path.Combine(dir, $"cities-extra-{n}.tsv.gz")));
        ExtraFiles = streams.Count - 1;
        try
        {
            using FileStream countries = File.OpenRead(Path.Combine(dir, "countries.tsv"));
            Catalog = PlaceCatalog.Load(streams, countries);
        }
        finally
        {
            foreach (Stream s in streams) s.Dispose();
        }
    }

    public PlaceCatalog Catalog { get; }

    public int ExtraFiles { get; }

    private static string FindFile(string name)
    {
        for (DirectoryInfo? dir = new(AppContext.BaseDirectory); dir is not null; dir = dir.Parent)
        {
            string candidate = Path.Combine(dir.FullName, "data", "geo", name);
            if (File.Exists(candidate)) return candidate;
        }

        throw new FileNotFoundException("No se encontró data/geo en el repositorio.", name);
    }
}

public sealed class FullPlaceCatalogTests(PlaceCatalogFixture main, FullPlaceCatalogFixture full)
    : IClassFixture<PlaceCatalogFixture>, IClassFixture<FullPlaceCatalogFixture>
{
    [Fact]
    public void Loads_every_populated_place_in_shards()
    {
        // Todas las entidades de clase P de GeoNames con zona horaria: ~5,2 millones en el principal y 3 fragmentos.
        Assert.Equal(3, full.ExtraFiles);
        Assert.InRange(full.Catalog.Count, 5_000_000, 5_500_000);
        Assert.Equal(main.Catalog.Countries.Length, full.Catalog.Countries.Length);
    }

    [Fact]
    public void Main_file_rows_keep_their_index()
    {
        // La interfaz cambia del catálogo principal al completo sin perder la selección: mismos índices.
        PlaceCatalog a = main.Catalog, b = full.Catalog;
        for (int i = 0; i < a.Count; i++)
            if (a[i].GeonameId != b[i].GeonameId) Assert.Fail($"Índice {i}: {a[i].GeonameId} ≠ {b[i].GeonameId}.");
        for (int c = 0; c < a.Countries.Length; c++)
            Assert.Equal(a.Countries[c].CapitalIndex, b.Countries[c].CapitalIndex);
        // Orden por población descendente en todo el catálogo (la búsqueda corta en cuanto el grupo 0 se llena).
        for (int i = a.Count; i < b.Count; i++)
            if (b[i].Population != 0) Assert.Fail($"Fila {i} de un fragmento con población {b[i].Population}.");
    }

    [Fact]
    public void Places_without_registered_population_are_searchable()
    {
        // Ewêne (Irak, GeoNames 89760) no tiene población registrada: solo está en los fragmentos.
        Assert.Equal(-1, main.Catalog.IndexOfGeonameId(89760));
        int index = full.Catalog.IndexOfGeonameId(89760);
        Assert.True(index >= main.Catalog.Count);
        Span<int> results = new int[64];
        int n = full.Catalog.Search("ewene, iq", results);
        Assert.Contains(index, results[..n].ToArray());
        Assert.Equal("Asia/Baghdad", full.Catalog[index].TimeZoneId);
        // Códigos de país y zonas horarias compartidos entre filas (memoria del catálogo completo).
        PlaceEntry baghdad = full.Catalog[full.Catalog.IndexOfGeonameId(98182)];
        Assert.Same(baghdad.CountryCode, full.Catalog[index].CountryCode);
        Assert.Same(baghdad.TimeZoneId, full.Catalog[index].TimeZoneId);
    }
}
