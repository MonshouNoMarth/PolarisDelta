using System.IO;
using Godot;

namespace PolarisDelta.Presentation;

/// <summary>
/// Lectura de los ficheros de <c>data/</c> (<c>geo/</c>, <c>mundane/</c>): desde <c>res://data/</c> (editor o .pck si
/// el filtro de exportación los incluye) o, en una exportación sin ellos, desde <c>data/</c> junto al ejecutable
/// (<see cref="AppFiles"/>).
/// </summary>
internal static class GeoData
{
    /// <exception cref="FileNotFoundException">No está en ninguno de los dos sitios.</exception>
    public static byte[] ReadBytes(string name) => ReadDataBytes("geo/" + name);

    /// <returns>El contenido de <c>data/geo/</c><paramref name="name"/>, o <c>null</c> si no está en ningún sitio.</returns>
    public static byte[]? TryReadBytes(string name)
    {
        string relativePath = "geo/" + name;
        return Godot.FileAccess.FileExists("res://data/" + relativePath) || File.Exists(ExternalPath(relativePath))
            ? ReadDataBytes(relativePath)
            : null;
    }

    /// <param name="relativePath">Ruta dentro de <c>data/</c> con «/» (p. ej. <c>mundane/foundations.tsv</c>).</param>
    /// <exception cref="FileNotFoundException">No está en ninguno de los dos sitios.</exception>
    public static byte[] ReadDataBytes(string relativePath)
    {
        string resource = "res://data/" + relativePath;
        if (Godot.FileAccess.FileExists(resource))
            return Godot.FileAccess.GetFileAsBytes(resource);

        string external = ExternalPath(relativePath);
        if (File.Exists(external)) return File.ReadAllBytes(external);
        throw new FileNotFoundException($"No se encuentra {relativePath} ({resource} ni {external}).");
    }

    private static string ExternalPath(string relativePath) =>
        Path.Combine(AppFiles.Directory("data"), relativePath.Replace('/', Path.DirectorySeparatorChar));
}
