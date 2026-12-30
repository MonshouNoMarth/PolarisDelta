using System;

namespace PolarisDelta.Core.Astro;

/// <summary>
/// Conversión día juliano ↔ fecha del calendario gregoriano (Meeus, <i>Astronomical Algorithms</i>, cap. 7)
/// sin asignaciones, para mostrar el instante durante el <i>scrubbing</i>. Válida desde 1582-10-15.
/// </summary>
public static class JulianDate
{
    /// <summary>Día juliano de una fecha gregoriana y hora decimal (mismo resultado que <c>swe_julday</c>).</summary>
    public static double ToJulianDay(int year, int month, int day, double hour)
    {
        if (month <= 2)
        {
            year -= 1;
            month += 12;
        }

        int a = (int)Math.Floor(year / 100.0);
        int b = 2 - a + (int)Math.Floor(a / 4.0);
        return Math.Floor(365.25 * (year + 4716)) + Math.Floor(30.6001 * (month + 1)) + day + b - 1524.5
               + hour / 24.0;
    }

    /// <summary>
    /// Día juliano de una fecha del calendario juliano (Meeus cap. 7 con B = 0; mismo resultado que
    /// <c>swe_julday</c> con <c>SE_JUL_CAL</c>). Para fechas históricas anteriores a la adopción del gregoriano.
    /// </summary>
    public static double ToJulianDayFromJulianCalendar(int year, int month, int day, double hour)
    {
        if (month <= 2)
        {
            year -= 1;
            month += 12;
        }

        return Math.Floor(365.25 * (year + 4716)) + Math.Floor(30.6001 * (month + 1)) + day - 1524.5 + hour / 24.0;
    }

    /// <summary>
    /// Convierte una fecha del calendario juliano a la misma jornada en el gregoriano (proléptico antes de 1582), que
    /// es el que usa toda la aplicación (<see cref="DateTime"/>, ISO 8601).
    /// </summary>
    public static DateTime JulianCalendarToGregorian(int year, int month, int day)
    {
        if (month is < 1 or > 12 || day < 1 || day > (month == 2 ? (year % 4 == 0 ? 29 : 28) : DateTime.DaysInMonth(2001, month)))
            throw new ArgumentOutOfRangeException(nameof(day), $"{year:D4}-{month:D2}-{day:D2} no existe en el calendario juliano.");
        FromJulianDay(ToJulianDayFromJulianCalendar(year, month, day, 12), out int y, out int m, out int d, out _, out _,
            out _);
        return new DateTime(y, m, d);
    }

    /// <summary>Fecha y hora redondeadas al segundo (con acarreo al día siguiente).</summary>
    public static void FromJulianDay(double jd, out int year, out int month, out int day, out int hour,
        out int minute, out int second)
    {
        long totalSeconds = (long)Math.Round((jd + 0.5) * 86400.0, MidpointRounding.AwayFromZero);
        long z = totalSeconds / 86400L;
        int secondOfDay = (int)(totalSeconds - z * 86400L);

        long alpha = (long)Math.Floor((z - 1867216.25) / 36524.25);
        long a = z + 1 + alpha - alpha / 4;
        long b = a + 1524;
        long c = (long)Math.Floor((b - 122.1) / 365.25);
        long d = (long)Math.Floor(365.25 * c);
        long e = (long)Math.Floor((b - d) / 30.6001);

        day = (int)(b - d - (long)Math.Floor(30.6001 * e));
        month = (int)(e < 14 ? e - 1 : e - 13);
        year = (int)(month > 2 ? c - 4716 : c - 4715);
        hour = secondOfDay / 3600;
        minute = secondOfDay % 3600 / 60;
        second = secondOfDay % 60;
    }
}
