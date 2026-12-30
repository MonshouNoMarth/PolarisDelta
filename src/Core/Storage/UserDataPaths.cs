using System;
using System.IO;

namespace PolarisDelta.Core.Storage;

/// <summary>
/// Carpeta de datos del usuario: <c>&lt;perfil&gt;/PolarisDelta</c>, es decir <c>C:\Users\Nombre\PolarisDelta</c>
/// en Windows, <c>/Users/nombre/PolarisDelta</c> en macOS y <c>/home/nombre/PolarisDelta</c> en Linux.
/// </summary>
public static class UserDataPaths
{
    public const string FolderName = "PolarisDelta";

    /// <summary>Base de datos SQLite de cartas natales.</summary>
    public const string ChartDatabaseFileName = "CNatales.db";

    /// <summary>Ajustes de la interfaz (tema, últimos lugares y carta elegidos).</summary>
    public const string SettingsFileName = "settings.cfg";

    /// <summary>Carpeta de datos del usuario (no se crea aquí).</summary>
    /// <exception cref="InvalidOperationException">El sistema no informa de un perfil de usuario.</exception>
    public static string DataDirectory
    {
        get
        {
            // UserProfile = %USERPROFILE% en Windows y $HOME en macOS/Linux.
            string home = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            if (string.IsNullOrEmpty(home))
                home = Environment.GetEnvironmentVariable("HOME") ?? string.Empty;
            if (string.IsNullOrEmpty(home))
                throw new InvalidOperationException("No se pudo determinar la carpeta del usuario.");
            return Path.Combine(home, FolderName);
        }
    }

    public static string ChartDatabasePath => Path.Combine(DataDirectory, ChartDatabaseFileName);

    public static string SettingsPath => Path.Combine(DataDirectory, SettingsFileName);
}
