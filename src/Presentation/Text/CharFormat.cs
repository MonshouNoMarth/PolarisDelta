using System;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Presentation.Text;

/// <summary>
/// Escritura de números y fechas en buffers <c>char</c> reutilizados, sin asignaciones (para el bucle por
/// frame). Cada método devuelve el número de caracteres escritos.
/// </summary>
public static class CharFormat
{
    /// <summary>Entero no negativo con al menos <paramref name="minDigits"/> dígitos.</summary>
    public static int WriteInt(long value, int minDigits, Span<char> destination)
    {
        if (value < 0) value = 0;
        int digits = 1;
        for (long v = value; v >= 10; v /= 10) digits++;
        if (digits < minDigits) digits = minDigits;
        for (int i = digits - 1; i >= 0; i--)
        {
            destination[i] = (char)('0' + (int)(value % 10));
            value /= 10;
        }

        return digits;
    }

    /// <summary>
    /// Valor en coma fija con <paramref name="decimals"/> decimales, redondeado; con signo explícito si
    /// <paramref name="forceSign"/>. Rellena la parte entera hasta <paramref name="minIntegerDigits"/>.
    /// </summary>
    public static int WriteFixed(double value, int decimals, int minIntegerDigits, bool forceSign,
        Span<char> destination)
    {
        long scale = 1;
        for (int i = 0; i < decimals; i++) scale *= 10;
        long scaled = (long)Math.Round(Math.Abs(value) * scale, MidpointRounding.AwayFromZero);
        int pos = 0;
        if (value < 0 && scaled != 0) destination[pos++] = '-';
        else if (forceSign) destination[pos++] = '+';
        pos += WriteInt(scaled / scale, minIntegerDigits, destination[pos..]);
        if (decimals > 0)
        {
            destination[pos++] = '.';
            pos += WriteInt(scaled % scale, decimals, destination[pos..]);
        }

        return pos;
    }

    /// <summary><c>AAAA-MM-DD HH:MM:SS</c> del día juliano (UT).</summary>
    public static int WriteDateTime(double julianDay, Span<char> destination)
    {
        JulianDate.FromJulianDay(julianDay, out int y, out int mo, out int d, out int h, out int mi, out int s);
        int pos = WriteInt(y, 4, destination);
        destination[pos++] = '-';
        pos += WriteInt(mo, 2, destination[pos..]);
        destination[pos++] = '-';
        pos += WriteInt(d, 2, destination[pos..]);
        destination[pos++] = ' ';
        pos += WriteInt(h, 2, destination[pos..]);
        destination[pos++] = ':';
        pos += WriteInt(mi, 2, destination[pos..]);
        destination[pos++] = ':';
        pos += WriteInt(s, 2, destination[pos..]);
        return pos;
    }

    public static int Write(ReadOnlySpan<char> text, Span<char> destination)
    {
        text.CopyTo(destination);
        return text.Length;
    }

    /// <summary>Rellena con espacios desde <paramref name="from"/> hasta <paramref name="to"/>.</summary>
    public static int PadTo(Span<char> destination, int from, int to)
    {
        for (int i = from; i < to; i++) destination[i] = ' ';
        return Math.Max(from, to);
    }
}
