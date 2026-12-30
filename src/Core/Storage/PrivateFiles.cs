using System;
using System.IO;

namespace PolarisDelta.Core.Storage;

/// <summary>
/// Permisos de los ficheros con datos personales (cartas natales, ajustes). En macOS y Linux se crean solo para su
/// dueño (carpeta 0700, ficheros 0600): con la máscara habitual (022) cualquier otra cuenta del equipo podría leerlos.
/// En Windows no hace nada: la carpeta del perfil ya limita el acceso a su usuario.
/// </summary>
internal static class PrivateFiles
{
    private const UnixFileMode OwnerFile = UnixFileMode.UserRead | UnixFileMode.UserWrite;
    private const UnixFileMode OwnerDirectory = OwnerFile | UnixFileMode.UserExecute;

    /// <summary>Crea la carpeta si no existe. No cambia los permisos de una que ya existía.</summary>
    public static void CreateDirectory(string path)
    {
        if (OperatingSystem.IsWindows()) Directory.CreateDirectory(path);
        else Directory.CreateDirectory(path, OwnerDirectory);
    }

    /// <summary>Crea el fichero vacío si no existe; si existe, retira el acceso de grupo y otros.</summary>
    /// <exception cref="IOException">No se puede crear.</exception>
    /// <exception cref="UnauthorizedAccessException">No hay permiso para crearlo.</exception>
    public static void EnsureFile(string path)
    {
        if (OperatingSystem.IsWindows()) return;
        if (!File.Exists(path))
        {
            using FileStream created = new(path, new FileStreamOptions
            {
                Mode = FileMode.OpenOrCreate, Access = FileAccess.Write, UnixCreateMode = OwnerFile,
            });
            return;
        }

        try
        {
            UnixFileMode mode = File.GetUnixFileMode(path);
            UnixFileMode restricted = mode & OwnerDirectory;
            if (mode != restricted) File.SetUnixFileMode(path, restricted);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Fichero de otro dueño o sistema de ficheros sin permisos Unix (FAT, red): se usa tal como está.
        }
    }
}
