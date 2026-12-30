using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using PolarisDelta.Core.Geo;

namespace PolarisDelta.Presentation.Places;

/// <summary>
/// Carga <see cref="PlaceCatalog"/> desde <c>data/geo/</c> (<see cref="GeoData"/>) en dos fases: primero el fichero
/// principal (~490 000 localidades con población conocida, ~1 s) y después, si existen, los fragmentos
/// <c>cities-extra-N.tsv.gz</c> con el resto del catálogo completo (5,2 millones, ~10 s). Las filas del principal
/// conservan su índice en el catálogo completo, así que la interfaz puede cambiar de uno a otro sin perder la selección.
/// El análisis se hace en un hilo de fondo.
/// </summary>
internal static class PlaceCatalogLoader
{
    private const string CitiesFile = "cities.tsv.gz";
    private const string ExtraFilePrefix = "cities-extra-";
    private const string ExtraFileSuffix = ".tsv.gz";
    private const string CountriesFile = "countries.tsv";

    /// <summary>Catálogo con el fichero principal.</summary>
    public static Task<PlaceCatalog> LoadAsync() => LoadFiles(includeExtras: false)!;

    /// <summary>Catálogo completo (principal y fragmentos), o <c>null</c> si no hay fragmentos.</summary>
    public static Task<PlaceCatalog?> LoadFullAsync() => LoadFiles(includeExtras: true);

    private static Task<PlaceCatalog?> LoadFiles(bool includeExtras)
    {
        // Lectura de bytes en el hilo que llama (FileAccess de Godot); el análisis, en segundo plano.
        var files = new List<byte[]> { GeoData.ReadBytes(CitiesFile) };
        if (includeExtras)
        {
            for (int n = 1; GeoData.TryReadBytes(ExtraFilePrefix + n + ExtraFileSuffix) is { } extra; n++)
                files.Add(extra);
            if (files.Count == 1) return Task.FromResult<PlaceCatalog?>(null);
        }

        byte[] countries = GeoData.ReadBytes(CountriesFile);
        return Task.Run<PlaceCatalog?>(() =>
        {
            var streams = new List<Stream>(files.Count);
            foreach (byte[] bytes in files) streams.Add(new MemoryStream(bytes, false));
            using var k = new MemoryStream(countries, false);
            return PlaceCatalog.Load(streams, k);
        });
    }
}
