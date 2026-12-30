using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace PolarisDelta.Core.Storage;

/// <summary>
/// Fichero de ajustes de texto (<c>clave="texto"</c> o <c>clave=entero</c> dentro de una sección <c>[ui]</c>).
/// </summary>
/// <remarks>
/// Sustituye a <c>ConfigFile</c> de Godot, con el que comparte formato: aquel interpreta cualquier <c>Variant</c>,
/// incluido <c>Object(…)</c> con un script incrustado, así que un <c>settings.cfg</c> manipulado ejecutaba código al
/// arrancar. Aquí solo hay textos y enteros; toda línea que no sea exactamente eso se ignora.
/// </remarks>
public sealed class SettingsFile
{
    /// <summary>Tamaño máximo que se lee; el fichero real ocupa unos 100 bytes.</summary>
    public const int MaxBytes = 64 * 1024;

    private const string SectionHeader = "[ui]";

    private readonly Dictionary<string, string> _texts = new(StringComparer.Ordinal);
    private readonly Dictionary<string, long> _integers = new(StringComparer.Ordinal);

    /// <summary>Lee el fichero; vacío si no existe, no se puede leer o supera <see cref="MaxBytes"/>.</summary>
    public static SettingsFile Load(string path)
    {
        try
        {
            if (!File.Exists(path)) return new SettingsFile();
            using var stream = new FileStream(path, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
            if (stream.Length > MaxBytes) return new SettingsFile();
            using var reader = new StreamReader(stream, Encoding.UTF8);
            return Parse(reader);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return new SettingsFile();
        }
    }

    public static SettingsFile Parse(TextReader reader)
    {
        ArgumentNullException.ThrowIfNull(reader);
        var settings = new SettingsFile();
        bool inSection = false;
        while (reader.ReadLine() is { } raw)
        {
            string line = raw.Trim();
            if (line.StartsWith('['))
            {
                inSection = line == SectionHeader;
                continue;
            }

            int equals = line.IndexOf('=');
            if (!inSection || equals <= 0) continue;
            string key = line[..equals].Trim();
            string value = line[(equals + 1)..].Trim();
            if (value.Length >= 2 && value[0] == '"' && value[^1] == '"' && IsPlainText(value.AsSpan(1, value.Length - 2)))
                settings._texts[key] = value[1..^1];
            else if (long.TryParse(value, NumberStyles.AllowLeadingSign, CultureInfo.InvariantCulture, out long number))
                settings._integers[key] = number;
        }

        return settings;
    }

    public string GetText(string key, string fallback) => _texts.GetValueOrDefault(key, fallback);

    public long GetInteger(string key, long fallback) => _integers.GetValueOrDefault(key, fallback);

    /// <summary>Entero de 32 bits; <paramref name="fallback"/> si falta o no cabe.</summary>
    public int GetInt32(string key, int fallback) =>
        _integers.TryGetValue(key, out long value) && value is >= int.MinValue and <= int.MaxValue ? (int)value : fallback;

    /// <exception cref="ArgumentException">El texto contiene comillas, barras invertidas o caracteres de control.</exception>
    public void Set(string key, string value)
    {
        ArgumentNullException.ThrowIfNull(value);
        if (!IsPlainText(value)) throw new ArgumentException("Texto de ajuste no admitido.", nameof(value));
        _texts[key] = value;
    }

    public void Set(string key, long value) => _integers[key] = value;

    public void WriteTo(TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        writer.Write(SectionHeader + "\n\n");
        foreach ((string key, string value) in _texts) writer.Write(key + "=\"" + value + "\"\n");
        foreach ((string key, long value) in _integers)
            writer.Write(key + "=" + value.ToString(CultureInfo.InvariantCulture) + "\n");
    }

    /// <summary>Guarda el fichero, con su carpeta si no existe, legible solo por su dueño.</summary>
    /// <exception cref="IOException">Error de escritura.</exception>
    /// <exception cref="UnauthorizedAccessException">Sin permiso de escritura.</exception>
    public void Save(string path)
    {
        string? directory = Path.GetDirectoryName(Path.GetFullPath(path));
        if (!string.IsNullOrEmpty(directory)) PrivateFiles.CreateDirectory(directory);
        PrivateFiles.EnsureFile(path);
        using var writer = new StreamWriter(path, false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: false));
        WriteTo(writer);
    }

    private static bool IsPlainText(ReadOnlySpan<char> text)
    {
        foreach (char c in text)
            if (c is '"' or '\\' || char.IsControl(c)) return false;
        return true;
    }
}
