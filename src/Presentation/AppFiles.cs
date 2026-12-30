using System.IO;
using Godot;

namespace PolarisDelta.Presentation;

/// <summary>
/// Carpetas de ficheros reales que acompañan a un ejecutable exportado (<c>ephe</c>, <c>data</c>): no van dentro del
/// <c>.pck</c> porque Swiss Ephemeris necesita ficheros del disco.
/// </summary>
internal static class AppFiles
{
    /// <summary>
    /// Ruta de la carpeta <paramref name="name"/> del programa exportado: junto al ejecutable o, en una aplicación de
    /// macOS (<c>.app</c>), en <c>Contents/Resources</c>. Si no está en ninguno de los dos sitios devuelve la primera,
    /// para que el mensaje de error nombre el lugar habitual.
    /// </summary>
    public static string Directory(string name)
    {
        string executableDirectory = Path.GetDirectoryName(OS.GetExecutablePath()) ?? ".";
        string beside = Path.Combine(executableDirectory, name);
        if (System.IO.Directory.Exists(beside)) return beside;

        string inBundle = Path.GetFullPath(Path.Combine(executableDirectory, "..", "Resources", name));
        return System.IO.Directory.Exists(inBundle) ? inBundle : beside;
    }
}
