using System;

namespace PolarisDelta.Core.Astro;

/// <summary>
/// Longitud zodiacal descompuesta en signo, grados, minutos y segundos de arco, redondeada al segundo
/// de arco más próximo (con acarreo: 29°59'59.6" pasa a 0°00'00" del signo siguiente).
/// </summary>
public readonly struct Dms
{
    private const long ArcsecondsPerCircle = 360L * 3600L;

    private Dms(ZodiacSign sign, int degrees, int minutes, int seconds)
    {
        Sign = sign;
        Degrees = degrees;
        Minutes = minutes;
        Seconds = seconds;
    }

    public ZodiacSign Sign { get; }

    /// <summary>Grados dentro del signo, 0–29.</summary>
    public int Degrees { get; }

    public int Minutes { get; }

    public int Seconds { get; }

    public static Dms FromLongitude(double longitude)
    {
        long total = (long)Math.Round(AngleMath.Normalize360(longitude) * 3600.0, MidpointRounding.AwayFromZero);
        total %= ArcsecondsPerCircle;
        int sign = (int)(total / 108000L);
        long inSign = total % 108000L;
        return new Dms((ZodiacSign)sign, (int)(inSign / 3600L), (int)(inSign % 3600L / 60L), (int)(inSign % 60L));
    }

    /// <summary>
    /// Escribe un ángulo con signo (latitud, declinación, velocidad) como <c>±DDD°MM'SS"</c> sin asignar memoria.
    /// Devuelve el número de caracteres escritos.
    /// </summary>
    public static int FormatSigned(double degrees, Span<char> destination)
    {
        long total = (long)Math.Round(Math.Abs(degrees) * 3600.0, MidpointRounding.AwayFromZero);
        int d = (int)(total / 3600L);
        int m = (int)(total % 3600L / 60L);
        int s = (int)(total % 60L);
        int pos = 0;
        destination[pos++] = degrees < 0 && total != 0 ? '-' : '+';
        pos += WriteNumber(d, d >= 100 ? 3 : 2, destination[pos..]);
        destination[pos++] = '°';
        pos += WriteNumber(m, 2, destination[pos..]);
        destination[pos++] = '\'';
        pos += WriteNumber(s, 2, destination[pos..]);
        destination[pos++] = '"';
        return pos;
    }

    /// <summary>Escribe <c>DD°MM'SS"</c> (grados dentro del signo) sin asignar memoria.</summary>
    public int FormatInSign(Span<char> destination)
    {
        int pos = WriteNumber(Degrees, 2, destination);
        destination[pos++] = '°';
        pos += WriteNumber(Minutes, 2, destination[pos..]);
        destination[pos++] = '\'';
        pos += WriteNumber(Seconds, 2, destination[pos..]);
        destination[pos++] = '"';
        return pos;
    }

    public override string ToString()
    {
        Span<char> buffer = stackalloc char[16];
        int n = FormatInSign(buffer);
        return new string(buffer[..n]);
    }

    private static int WriteNumber(int value, int minDigits, Span<char> destination)
    {
        int digits = 1;
        for (int v = value; v >= 10; v /= 10) digits++;
        if (digits < minDigits) digits = minDigits;
        for (int i = digits - 1; i >= 0; i--)
        {
            destination[i] = (char)('0' + value % 10);
            value /= 10;
        }
        return digits;
    }
}
