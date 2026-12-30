using System;
using System.IO;
using Godot;
using PolarisDelta.Core.Storage;
using PolarisDelta.Presentation.Theme;

namespace PolarisDelta.Presentation;

/// <summary>
/// Preferencias de la interfaz en <c>&lt;perfil&gt;/PolarisDelta/settings.cfg</c> (junto a <c>CNatales.db</c>):
/// tema, país, ciudad y carta elegidos la última vez. Se leen al arrancar y se escriben en cada cambio del usuario.
/// </summary>
internal sealed class AppSettings
{
    private readonly string? _path;

    private AppSettings(string? path) => _path = path;

    public ThemeKind Theme { get; set; } = ThemeKind.Dark;

    public string CountryCode { get; set; } = "ES";

    /// <summary>Identificador GeoNames de la ciudad (Madrid por defecto).</summary>
    public int CityGeonameId { get; set; } = 3117735;

    /// <summary>Última carta natal elegida (id en <c>CNatales.db</c>), 0 = ninguna.</summary>
    public long ChartId { get; set; }

    /// <summary>Carta fundacional elegida en País (clave de la biblioteca), vacía = cielo actual en la capital.</summary>
    public string FoundationKey { get; set; } = string.Empty;

    public static AppSettings Load()
    {
        string? path = null;
        try
        {
            path = UserDataPaths.SettingsPath;
        }
        catch (InvalidOperationException ex)
        {
            GD.PushWarning("Ajustes no persistentes: " + ex.Message);
        }

        var settings = new AppSettings(path);
        if (path is null) return settings;

        // No usar ConfigFile de Godot: ejecuta los scripts que lleve incrustados el fichero (SECURITY.md).
        SettingsFile f = SettingsFile.Load(path);
        settings.Theme = Enum.TryParse(f.GetText("theme", ""), out ThemeKind theme) && Enum.IsDefined(theme) ? theme : ThemeKind.Dark;
        settings.CountryCode = f.GetText("country", settings.CountryCode);
        settings.CityGeonameId = f.GetInt32("city_geoname_id", settings.CityGeonameId);
        settings.ChartId = f.GetInteger("chart_id", 0);
        settings.FoundationKey = f.GetText("foundation", string.Empty);
        return settings;
    }

    public void Save()
    {
        if (_path is null) return;
        try
        {
            var file = new SettingsFile();
            file.Set("theme", Theme.ToString());
            file.Set("country", CountryCode);
            file.Set("foundation", FoundationKey);
            file.Set("city_geoname_id", CityGeonameId);
            file.Set("chart_id", ChartId);
            file.Save(_path);
        }
        catch (IOException ex)
        {
            GD.PushWarning($"No se pudieron guardar los ajustes en {_path}: {ex.Message}");
        }
        catch (UnauthorizedAccessException ex)
        {
            GD.PushWarning($"No se pudieron guardar los ajustes en {_path}: {ex.Message}");
        }
    }
}
