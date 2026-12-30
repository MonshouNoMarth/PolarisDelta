using System;

namespace PolarisDelta.Core.Astro;

/// <summary>
/// Conversión de hora civil local a UTC con las reglas reales de la zona horaria IANA (incluido el horario
/// de verano histórico). Nunca usa un desfase fijo. Para fechas anteriores a la hora estándar, la zona especial
/// <see cref="LocalMeanTime"/> («LMT») toma la hora local media del lugar: UT = hora local − longitud / 15°.
/// </summary>
public static class CivilTime
{
    /// <summary>Zona especial: hora local media del lugar (desfase = longitud este / 15° por hora).</summary>
    public const string LocalMeanTime = "LMT";

    /// <summary>True si <paramref name="timeZoneId"/> es la hora local media («LMT», sin distinguir mayúsculas).</summary>
    public static bool IsLocalMeanTime(string? timeZoneId) =>
        string.Equals(timeZoneId?.Trim(), LocalMeanTime, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// Como <see cref="ToUtc(DateTime, string, AmbiguousTimePolicy)"/>, pero admite también
    /// <see cref="LocalMeanTime"/>, que necesita la longitud geográfica del lugar (grados, positiva al este).
    /// </summary>
    public static DateTime ToUtc(DateTime local, string timeZoneId, double longitude,
        AmbiguousTimePolicy ambiguity = AmbiguousTimePolicy.Reject)
    {
        if (!IsLocalMeanTime(timeZoneId)) return ToUtc(local, timeZoneId, ambiguity);
        if (double.IsNaN(longitude) || longitude is < -180 or > 180)
            throw new ArgumentOutOfRangeException(nameof(longitude), longitude, "Debe estar entre −180 y 180.");
        DateTime wall = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        // 1° de longitud = 4 minutos = 240 s; redondeo al tick (100 ns).
        long ticks = (long)Math.Round(longitude * 240.0 * TimeSpan.TicksPerSecond, MidpointRounding.AwayFromZero);
        return DateTime.SpecifyKind(wall - TimeSpan.FromTicks(ticks), DateTimeKind.Utc);
    }

    /// <summary>
    /// Convierte una fecha/hora civil (sin zona) a UTC.
    /// </summary>
    /// <param name="local">Fecha y hora de pared. Se ignora su <see cref="DateTime.Kind"/>.</param>
    /// <param name="timeZoneId">Identificador IANA, p. ej. <c>Europe/Madrid</c>.</param>
    /// <param name="ambiguity">Qué hacer con horas repetidas al salir del horario de verano.</param>
    /// <exception cref="TimeZoneNotFoundException">La zona no existe.</exception>
    /// <exception cref="ArgumentException">La hora no existe (salto al entrar en horario de verano) o es ambigua
    /// y <paramref name="ambiguity"/> es <see cref="AmbiguousTimePolicy.Reject"/>.</exception>
    public static DateTime ToUtc(DateTime local, string timeZoneId,
        AmbiguousTimePolicy ambiguity = AmbiguousTimePolicy.Reject)
    {
        if (IsLocalMeanTime(timeZoneId))
            throw new ArgumentException("La hora local media (LMT) necesita la longitud del lugar.", nameof(timeZoneId));
        CivilZone zone = CivilZone.Find(timeZoneId);
        DateTime wall = DateTime.SpecifyKind(local, DateTimeKind.Unspecified);
        int count = zone.OffsetsAtWall(wall, out TimeSpan standard, out TimeSpan daylight);
        if (count == 0)
            throw new ArgumentException(
                $"La hora {wall:yyyy-MM-dd HH:mm:ss} no existe en {timeZoneId} (cambio al horario de verano).",
                nameof(local));

        TimeSpan offset = count == 1
            ? standard
            : ambiguity switch
            {
                AmbiguousTimePolicy.PreferStandardTime => standard,
                AmbiguousTimePolicy.PreferDaylightTime => daylight,
                _ => throw new ArgumentException(
                    $"La hora {wall:yyyy-MM-dd HH:mm:ss} es ambigua en {timeZoneId} (se repite al salir del horario de verano).",
                    nameof(local)),
            };

        return DateTime.SpecifyKind(wall - offset, DateTimeKind.Utc);
    }

    /// <summary>
    /// True si la hora de pared se repite en la zona (salida del horario de verano). Falso para <c>LMT</c> y para zonas
    /// que no existen.
    /// </summary>
    public static bool IsAmbiguous(DateTime local, string? timeZoneId)
    {
        if (string.IsNullOrWhiteSpace(timeZoneId) || IsLocalMeanTime(timeZoneId)) return false;
        try
        {
            return CivilZone.Find(timeZoneId.Trim())
                .OffsetsAtWall(DateTime.SpecifyKind(local, DateTimeKind.Unspecified), out _, out _) == 2;
        }
        catch (TimeZoneNotFoundException)
        {
            return false;
        }
    }

    /// <summary>Desfase UTC vigente en la zona para una hora civil no ambigua.</summary>
    public static TimeSpan OffsetAt(DateTime local, string timeZoneId)
    {
        DateTime utc = ToUtc(local, timeZoneId, AmbiguousTimePolicy.PreferStandardTime);
        return DateTime.SpecifyKind(local, DateTimeKind.Unspecified) - DateTime.SpecifyKind(utc, DateTimeKind.Unspecified);
    }
}
