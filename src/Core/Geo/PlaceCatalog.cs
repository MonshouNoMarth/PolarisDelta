using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Text;

namespace PolarisDelta.Core.Geo;

/// <summary>
/// Catálogo país–ciudad para los selectores de lugar: localidades pobladas de GeoNames con coordenadas y zona
/// horaria IANA (las que contenga <c>data/geo/cities.tsv.gz</c>), y ~250 países con nombre en español y capital.
/// </summary>
/// <remarks>
/// <para>Datos: <c>data/geo/cities.tsv.gz</c> y <c>data/geo/countries.tsv</c>, generados con
/// <c>tools/build_places.py</c> (GeoNames, CC BY 4.0; nombres de país de Unicode CLDR).</para>
/// <para>Inmutable tras la carga, que puede hacerse en un hilo de fondo. La búsqueda reutiliza buffers internos:
/// llamarla siempre desde el mismo hilo (el de la interfaz). No se usa en bucles por frame.</para>
/// </remarks>
public sealed class PlaceCatalog
{
    private const int TierCount = 4;
    private const double EarthRadiusKm = 6371.0;
    private const double KmPerDegree = EarthRadiusKm * Math.PI / 180;

    /// <summary>Margen de redondeo de la banda de latitudes de <see cref="PickNear"/>.</summary>
    private const double BandMarginDegrees = 1e-6;

    // Capacidad inicial de las listas de carga: el fichero principal tiene ~490 000 filas; con los fragmentos
    // (5,2 millones en total) las listas crecen solas. Reservar millones de antemano encarece la carga rápida.
    private const int InitialCapacity = 500_000;

    private readonly PlaceEntry[] _places;
    private readonly int[] _placeCountry;
    private readonly string[] _keys;
    private readonly string?[] _altKeys;
    private readonly CountryEntry[] _countries;
    private readonly string[] _countryKeys;
    private readonly Dictionary<string, int> _countryByCode;
    private readonly Dictionary<int, int> _byGeonameId;

    // Grupo de relevancia (0–3, −1 = descartado) de cada núcleo en la última búsqueda: N bytes en lugar de
    // cuatro buffers de N enteros.
    private readonly sbyte[] _tierOf;
    private readonly int[] _tierCounts = new int[TierCount];
    private readonly bool[] _countryMask;

    private PlaceCatalog(List<PlaceEntry> places, List<string> keys, List<string?> altKeys,
        List<(string Code, string Name, int CapitalGeonameId)> countries)
    {
        _places = places.ToArray();
        _keys = keys.ToArray();
        _altKeys = altKeys.ToArray();
        _byGeonameId = new Dictionary<int, int>(_places.Length);
        for (int i = 0; i < _places.Length; i++)
            _byGeonameId.TryAdd(_places[i].GeonameId, i);

        var firstByCountry = new Dictionary<string, int>(StringComparer.Ordinal);
        for (int i = 0; i < _places.Length; i++)
            firstByCountry.TryAdd(_places[i].CountryCode, i); // filas ordenadas por población: la primera es la mayor

        CompareInfo spanish = CultureInfo.GetCultureInfo("es-ES").CompareInfo;
        countries.Sort((a, b) => spanish.Compare(a.Name, b.Name, CompareOptions.IgnoreCase));
        var entries = new List<CountryEntry>(countries.Count);
        foreach ((string code, string name, int capitalId) in countries)
        {
            int capital = capitalId != 0 && _byGeonameId.TryGetValue(capitalId, out int c) ? c
                : firstByCountry.GetValueOrDefault(code, -1);
            if (capital < 0) continue;
            entries.Add(new CountryEntry(code, name, capital));
        }

        _countries = entries.ToArray();
        _countryKeys = new string[_countries.Length];
        _countryByCode = new Dictionary<string, int>(_countries.Length, StringComparer.OrdinalIgnoreCase);
        for (int i = 0; i < _countries.Length; i++)
        {
            _countryKeys[i] = Normalize(_countries[i].Name);
            _countryByCode[_countries[i].Code] = i;
        }

        _placeCountry = new int[_places.Length];
        for (int i = 0; i < _places.Length; i++)
            _placeCountry[i] = _countryByCode.GetValueOrDefault(_places[i].CountryCode, -1);

        _countryMask = new bool[_countries.Length];
        _tierOf = new sbyte[_places.Length];
    }

    /// <summary>Número de núcleos de población.</summary>
    public int Count => _places.Length;

    /// <summary>Países ordenados alfabéticamente (español).</summary>
    public ReadOnlySpan<CountryEntry> Countries => _countries;

    public ref readonly PlaceEntry this[int index] => ref _places[index];

    /// <summary>Carga los ficheros del catálogo (ciudades comprimidas con gzip y países en texto).</summary>
    /// <exception cref="InvalidDataException">Alguna fila está mal formada.</exception>
    public static PlaceCatalog Load(Stream citiesGzip, Stream countriesTsv) => Load([citiesGzip], countriesTsv);

    /// <summary>
    /// Carga varios ficheros de ciudades en orden (el principal y los fragmentos <c>cities-extra-N.tsv.gz</c>):
    /// los índices de las filas del primero coinciden con los de <see cref="Load(Stream, Stream)"/> sobre él solo.
    /// </summary>
    /// <exception cref="InvalidDataException">Alguna fila está mal formada.</exception>
    public static PlaceCatalog Load(IReadOnlyList<Stream> citiesGzip, Stream countriesTsv)
    {
        ArgumentNullException.ThrowIfNull(citiesGzip);
        ArgumentNullException.ThrowIfNull(countriesTsv);
        var loader = new RowLoader();
        foreach (Stream stream in citiesGzip)
        {
            ArgumentNullException.ThrowIfNull(stream);
            using var gzip = new GZipStream(stream, CompressionMode.Decompress, leaveOpen: true);
            using var cities = new StreamReader(gzip, Encoding.UTF8);
            loader.Read(cities);
        }

        using var countries = new StreamReader(countriesTsv, Encoding.UTF8, leaveOpen: true);
        return loader.Finish(countries);
    }

    /// <summary>Lee el catálogo desde texto ya descomprimido (formato de <c>tools/build_places.py</c>).</summary>
    /// <exception cref="InvalidDataException">Alguna fila está mal formada.</exception>
    public static PlaceCatalog Parse(TextReader cities, TextReader countries)
    {
        ArgumentNullException.ThrowIfNull(cities);
        ArgumentNullException.ThrowIfNull(countries);
        var loader = new RowLoader();
        loader.Read(cities);
        return loader.Finish(countries);
    }

    /// <summary>Acumula filas de uno o varios ficheros de ciudades.</summary>
    private sealed class RowLoader
    {
        private readonly List<PlaceEntry> _places = new(InitialCapacity);
        private readonly List<string> _keys = new(InitialCapacity);
        private readonly List<string?> _altKeys = new(InitialCapacity);

        // Códigos de país y zonas horarias se repiten millones de veces: una sola instancia de cada uno.
        private readonly Dictionary<string, string> _shared = new(StringComparer.Ordinal);

        public void Read(TextReader cities)
        {
            int lineNumber = 0;
            while (cities.ReadLine() is { } line)
            {
                lineNumber++;
                if (line.Length == 0) continue;
                string[] f = line.Split('\t');
                if (f.Length < 7 ||
                    !int.TryParse(f[0], NumberStyles.Integer, CultureInfo.InvariantCulture, out int id) ||
                    !double.TryParse(f[3], NumberStyles.Float, CultureInfo.InvariantCulture, out double lat) ||
                    !double.TryParse(f[4], NumberStyles.Float, CultureInfo.InvariantCulture, out double lon) ||
                    !int.TryParse(f[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int population) ||
                    lat is < -90 or > 90 || lon is < -180 or > 180 || f[1].Length == 0 || f[6].Length == 0)
                    throw new InvalidDataException($"Fila de ciudad mal formada en la línea {lineNumber}: «{line}».");

                string key = Normalize(f[1]);
                _places.Add(new PlaceEntry(id, f[1], Share(f[2]), lat, lon, population, Share(f[6])));
                _keys.Add(string.Equals(key, f[1], StringComparison.Ordinal) ? f[1] : key);
                _altKeys.Add(f.Length > 7 && f[7].Length > 0 ? "|" + Normalize(f[7]) + "|" : null);
            }
        }

        public PlaceCatalog Finish(TextReader countries)
        {
            var countryRows = ReadCountries(countries);
            return new PlaceCatalog(_places, _keys, _altKeys, countryRows);
        }

        private string Share(string value)
        {
            if (_shared.TryGetValue(value, out string? shared)) return shared;
            _shared.Add(value, value);
            return value;
        }
    }

    private static List<(string Code, string Name, int CapitalGeonameId)> ReadCountries(TextReader countries)
    {
        var countryRows = new List<(string, string, int)>(260);
        int lineNumber = 0;
        while (countries.ReadLine() is { } line)
        {
            lineNumber++;
            if (line.Length == 0) continue;
            string[] f = line.Split('\t');
            if (f.Length < 3 || f[0].Length != 2 ||
                !int.TryParse(f[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int capital))
                throw new InvalidDataException($"Fila de país mal formada en la línea {lineNumber}: «{line}».");
            countryRows.Add((f[0], f[1], capital));
        }

        return countryRows;
    }

    /// <summary>
    /// Núcleo elegido al pulsar un mapa en (<paramref name="latitude"/>, <paramref name="longitude"/>): el más
    /// poblado a menos de <paramref name="radiusKm"/> km o, si no hay ninguno, el más cercano. −1 si el catálogo está
    /// vacío. Recorre todo el catálogo, pero solo calcula distancias en la banda de latitudes
    /// que puede contener el resultado (acción del usuario).
    /// </summary>
    public int PickNear(double latitude, double longitude, double radiusKm)
    {
        int best = -1;
        int nearest = -1;
        double nearestKm = double.MaxValue;
        // La distancia nunca es menor que la diferencia de latitudes: fuera de esta banda no hace falta trigonometría.
        double bandDegrees = double.MaxValue;
        for (int i = 0; i < _places.Length; i++)
        {
            ref readonly PlaceEntry p = ref _places[i];
            if (Math.Abs(p.Latitude - latitude) > bandDegrees) continue;
            double km = DistanceKm(latitude, longitude, p.Latitude, p.Longitude);
            if (km < nearestKm)
            {
                nearestKm = km;
                nearest = i;
                bandDegrees = Math.Max(radiusKm, nearestKm) / KmPerDegree + BandMarginDegrees;
            }

            if (km <= radiusKm && (best < 0 || p.Population > _places[best].Population)) best = i;
        }

        return best >= 0 ? best : nearest;
    }

    /// <summary>Distancia ortodrómica (km) sobre una esfera de 6371 km.</summary>
    public static double DistanceKm(double lat1, double lon1, double lat2, double lon2)
    {
        const double rad = Math.PI / 180;
        double dLat = (lat2 - lat1) * rad;
        double dLon = (lon2 - lon1) * rad;
        double a = Math.Sin(dLat / 2) * Math.Sin(dLat / 2) +
                   Math.Cos(lat1 * rad) * Math.Cos(lat2 * rad) * Math.Sin(dLon / 2) * Math.Sin(dLon / 2);
        return 2 * EarthRadiusKm * Math.Asin(Math.Min(1, Math.Sqrt(a)));
    }

    /// <summary>Índice del núcleo con ese identificador GeoNames, o −1.</summary>
    public int IndexOfGeonameId(int geonameId) => _byGeonameId.GetValueOrDefault(geonameId, -1);

    /// <summary>Índice del país (en <see cref="Countries"/>) con ese código ISO alfa-2, o −1.</summary>
    public int IndexOfCountry(string code) => _countryByCode.GetValueOrDefault(code, -1);

    /// <summary>Nombre en español del país, o el propio código si no figura.</summary>
    public string CountryName(string code)
    {
        int i = IndexOfCountry(code);
        return i < 0 ? code : _countries[i].Name;
    }

    /// <summary>Texto de una ciudad para listas: «Nombre · País».</summary>
    public string Describe(int index)
    {
        ref readonly PlaceEntry p = ref _places[index];
        return p.Name + " · " + CountryName(p.CountryCode);
    }

    /// <summary>
    /// Busca núcleos de población por nombre, sin distinguir mayúsculas ni acentos («malaga» encuentra Málaga).
    /// Admite filtro de país tras una coma: «valencia, venezuela» o «san fernando, es».
    /// </summary>
    /// <returns>Número de índices escritos en <paramref name="results"/>, por relevancia (nombre que empieza
    /// por el texto o exónimo exacto; prefijo de un nombre alternativo; inicio de otra palabra del nombre; texto
    /// contenido) y, dentro de cada grupo, por población descendente.</returns>
    public int Search(string query, Span<int> results)
    {
        ArgumentNullException.ThrowIfNull(query);
        int limit = Math.Min(results.Length, _places.Length);
        if (limit == 0) return 0;

        string cityPart = query;
        bool filterCountry = false;
        int comma = query.LastIndexOf(',');
        if (comma >= 0)
        {
            cityPart = query[..comma];
            string countryPart = Normalize(query.AsSpan(comma + 1));
            if (countryPart.Length > 0)
            {
                filterCountry = true;
                Array.Clear(_countryMask);
                for (int c = 0; c < _countries.Length; c++)
                {
                    _countryMask[c] = _countryKeys[c].StartsWith(countryPart, StringComparison.Ordinal) ||
                                      (countryPart.Length == 2 &&
                                       string.Equals(_countries[c].Code, countryPart, StringComparison.OrdinalIgnoreCase));
                }
            }
        }

        string q = Normalize(cityPart);
        if (q.Length == 0 && !filterCountry) return 0;
        string altNeedle = "|" + q;
        Array.Clear(_tierCounts);

        // Pasada 1: grupo de cada núcleo y recuento por grupo. Las filas van por población descendente, así que
        // cuando el grupo 0 llena el límite ningún núcleo posterior podría entrar.
        int scanned = _places.Length;
        for (int i = 0; i < _places.Length; i++)
        {
            int tier = -1;
            if (!filterCountry || (_placeCountry[i] >= 0 && _countryMask[_placeCountry[i]]))
                tier = q.Length == 0 ? 1 : TierOf(i, q, altNeedle);
            _tierOf[i] = (sbyte)tier;
            if (tier >= 0) _tierCounts[tier]++;
            if (_tierCounts[0] >= limit)
            {
                scanned = i + 1;
                break;
            }
        }

        // Pasada 2: colocación estable por grupo (orden de población dentro de cada grupo).
        Span<int> offsets = stackalloc int[TierCount];
        int written = 0;
        for (int t = 0; t < TierCount; t++)
        {
            offsets[t] = written;
            written = Math.Min(limit, written + _tierCounts[t]);
        }

        Span<int> ends = stackalloc int[TierCount];
        for (int t = 0; t < TierCount; t++)
            ends[t] = t + 1 < TierCount ? offsets[t + 1] : written;

        for (int i = 0; i < scanned; i++)
        {
            int tier = _tierOf[i];
            if (tier < 0 || offsets[tier] >= ends[tier]) continue;
            results[offsets[tier]++] = i;
        }

        return written;
    }

    /// <summary>Busca países por nombre en español (sin acentos) o código ISO.</summary>
    /// <returns>Número de índices (en <see cref="Countries"/>) escritos; vacío = todos, por orden alfabético.</returns>
    public int SearchCountries(string query, Span<int> results)
    {
        ArgumentNullException.ThrowIfNull(query);
        string q = Normalize(query);
        int written = 0;
        // Pasada 1: código exacto y prefijo; pasada 2: contenido.
        for (int pass = 0; pass < 2; pass++)
        {
            for (int c = 0; c < _countries.Length && written < results.Length; c++)
            {
                string key = _countryKeys[c];
                bool hit = pass == 0
                    ? key.StartsWith(q, StringComparison.Ordinal) ||
                      (q.Length == 2 && string.Equals(_countries[c].Code, q, StringComparison.OrdinalIgnoreCase))
                    : q.Length > 0 && !key.StartsWith(q, StringComparison.Ordinal) &&
                      !(q.Length == 2 && string.Equals(_countries[c].Code, q, StringComparison.OrdinalIgnoreCase)) &&
                      key.Contains(q, StringComparison.Ordinal);
                if (hit) results[written++] = c;
            }

            if (q.Length == 0) break;
        }

        return written;
    }

    /// <summary>
    /// Clave de búsqueda: minúsculas, sin diacríticos y con ligaduras latinas desplegadas
    /// (<c>Málaga → malaga</c>, <c>Łódź → lodz</c>, <c>Straße → strasse</c>).
    /// </summary>
    public static string Normalize(ReadOnlySpan<char> text)
    {
        text = text.Trim();
        bool ascii = true;
        foreach (char ch in text)
        {
            if (ch > 0x7F)
            {
                ascii = false;
                break;
            }
        }

        if (ascii)
        {
            Span<char> lower = text.Length <= 256 ? stackalloc char[text.Length] : new char[text.Length];
            text.ToLowerInvariant(lower);
            return new string(lower);
        }

        string decomposed = text.ToString().Normalize(NormalizationForm.FormD);
        var sb = new StringBuilder(decomposed.Length);
        foreach (char ch in decomposed)
        {
            if (CharUnicodeInfo.GetUnicodeCategory(ch) == UnicodeCategory.NonSpacingMark) continue;
            switch (char.ToLowerInvariant(ch))
            {
                case 'ß': sb.Append("ss"); break;
                case 'æ': sb.Append("ae"); break;
                case 'œ': sb.Append("oe"); break;
                case 'þ': sb.Append("th"); break;
                case 'ø': sb.Append('o'); break;
                case 'ł': sb.Append('l'); break;
                case 'đ': sb.Append('d'); break;
                case 'ð': sb.Append('d'); break;
                case 'ı': sb.Append('i'); break;
                case '’' or 'ʻ' or 'ʼ' or '`': sb.Append('\''); break;
                case var lower: sb.Append(lower); break;
            }
        }

        return sb.ToString();
    }

    private int TierOf(int index, string q, string altNeedle)
    {
        string key = _keys[index];
        string? alt = _altKeys[index];
        // Nombre exacto o que empieza por el texto: un solo grupo, por población («mad» → Madrid antes que Mád).
        if (key.StartsWith(q, StringComparison.Ordinal))
            return 0;

        if (alt is not null)
        {
            int at0 = alt.IndexOf(altNeedle, StringComparison.Ordinal);
            if (at0 >= 0)
            {
                // Exónimo exacto («londres» → London) compite con el grupo anterior, por población.
                int end = at0 + altNeedle.Length;
                return end < alt.Length && alt[end] == '|' ? 0 : 1;
            }
        }

        int at = key.IndexOf(q, StringComparison.Ordinal);
        if (at > 0)
        {
            char before = key[at - 1];
            if (before is ' ' or '-' or '\'' or '(') return 2;
            if (q.Length >= 3) return 3;
        }

        return -1;
    }
}
