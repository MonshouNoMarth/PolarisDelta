using System;
using System.IO;
using Godot;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Modules;

namespace PolarisDelta.Presentation;

/// <summary>
/// Autoload que posee la única instancia de <see cref="EphemerisService"/>: la crea al arrancar
/// (<c>swe_set_ephe_path</c>) y la libera al salir (<c>swe_close</c>).
/// </summary>
public partial class EphemerisHost : Node
{
    public static EphemerisService? Service { get; private set; }

    public static ChartCalculator? Calculator { get; private set; }

    /// <summary>Mensaje de error si la inicialización falló (carpeta ephe/ ausente, etc.).</summary>
    public static string? InitializationError { get; private set; }

    public override void _EnterTree()
    {
        if (Service is not null) return;
        string path = ResolveEphemerisDirectory();
        try
        {
            Service = new EphemerisService(path);
            Calculator = new ChartCalculator(Service);
            InitializationError = null;
        }
        catch (Exception ex) when (ex is IOException or EphemerisException or ArgumentException)
        {
            InitializationError = $"No se pudo inicializar Swiss Ephemeris en {path}: {ex.Message}";
            GD.PushError(InitializationError);
        }
    }

    public override void _ExitTree()
    {
        Calculator = null;
        Service?.Dispose();
        Service = null;
    }

    private static string ResolveEphemerisDirectory()
    {
        // En el editor los ficheros están en res://ephe/. En una exportación res:// vive dentro del .pck y
        // Swiss Ephemeris necesita ficheros reales: se esperan en ephe/ junto al ejecutable (en macOS, en
        // Contents/Resources de la aplicación).
        if (OS.HasFeature("editor"))
            return ProjectSettings.GlobalizePath("res://ephe/");
        return AppFiles.Directory("ephe");
    }
}
