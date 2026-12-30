using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;

namespace PolarisDelta.Core.Export;

/// <summary>
/// Tabla CSV (RFC 4180): separador coma, fin de línea CRLF, campos entre comillas solo si contienen coma, comillas o
/// saltos de línea. Los números se escriben con la cultura invariante (punto decimal) y en ida y vuelta exacta
/// (<c>R</c>), sea cual sea la configuración regional del sistema. Se guarda en UTF-8 con BOM para que las hojas de
/// cálculo reconozcan los acentos y los glifos. Asigna memoria: solo en acciones del usuario.
/// </summary>
public sealed class CsvTable
{
    private readonly string[] _header;
    private readonly List<string[]> _rows = [];

    public CsvTable(params string[] header)
    {
        ArgumentNullException.ThrowIfNull(header);
        if (header.Length == 0) throw new ArgumentException("La tabla necesita al menos una columna.", nameof(header));
        _header = header;
    }

    public int ColumnCount => _header.Length;

    public int RowCount => _rows.Count;

    /// <exception cref="ArgumentException">El número de campos no coincide con el de columnas.</exception>
    public void AddRow(params string[] fields)
    {
        ArgumentNullException.ThrowIfNull(fields);
        if (fields.Length != _header.Length)
            throw new ArgumentException($"La fila tiene {fields.Length} campos y la tabla {_header.Length} columnas.",
                nameof(fields));
        _rows.Add(fields);
    }

    /// <summary>Número en ida y vuelta exacta con punto decimal; vacío si es NaN (dato que no existe).</summary>
    public static string Number(double value) =>
        double.IsNaN(value) ? string.Empty : value.ToString("R", CultureInfo.InvariantCulture);

    /// <summary>Número con <paramref name="decimals"/> decimales y punto decimal; vacío si es NaN.</summary>
    public static string Number(double value, int decimals) =>
        double.IsNaN(value) ? string.Empty : value.ToString("F" + decimals, CultureInfo.InvariantCulture);

    public static string Number(long value) => value.ToString(CultureInfo.InvariantCulture);

    public void WriteTo(TextWriter writer)
    {
        ArgumentNullException.ThrowIfNull(writer);
        WriteLine(writer, _header);
        foreach (string[] row in _rows) WriteLine(writer, row);
    }

    public override string ToString()
    {
        using var writer = new StringWriter(CultureInfo.InvariantCulture);
        WriteTo(writer);
        return writer.ToString();
    }

    /// <summary>Guarda en <paramref name="path"/> (UTF-8 con BOM), sustituyendo el fichero si existe.</summary>
    public void Save(string path)
    {
        using var writer = new StreamWriter(path, false, new UTF8Encoding(encoderShouldEmitUTF8Identifier: true));
        WriteTo(writer);
    }

    private static void WriteLine(TextWriter writer, string[] fields)
    {
        for (int i = 0; i < fields.Length; i++)
        {
            if (i > 0) writer.Write(',');
            WriteField(writer, fields[i] ?? string.Empty);
        }

        writer.Write("\r\n");
    }

    private static void WriteField(TextWriter writer, string field)
    {
        if (field.AsSpan().IndexOfAny(",\"\r\n") < 0)
        {
            writer.Write(field);
            return;
        }

        writer.Write('"');
        writer.Write(field.Replace("\"", "\"\"", StringComparison.Ordinal));
        writer.Write('"');
    }
}
