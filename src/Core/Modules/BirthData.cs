using System;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Modules;

/// <summary>Datos de nacimiento en hora civil local y zona IANA.</summary>
public readonly struct BirthData
{
    public BirthData(DateTime localDateTime, string timeZoneId, GeoLocation location,
        AmbiguousTimePolicy ambiguity = AmbiguousTimePolicy.Reject)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(timeZoneId);
        LocalDateTime = DateTime.SpecifyKind(localDateTime, DateTimeKind.Unspecified);
        TimeZoneId = timeZoneId;
        Location = location;
        Ambiguity = ambiguity;
    }

    public DateTime LocalDateTime { get; }

    public string TimeZoneId { get; }

    public GeoLocation Location { get; }

    /// <summary>
    /// Qué desfase usar si la hora se repite al salir del horario de verano (elegido por el usuario); con
    /// <see cref="AmbiguousTimePolicy.Reject"/> una hora repetida es un error.
    /// </summary>
    public AmbiguousTimePolicy Ambiguity { get; }

    /// <summary>
    /// Instante UTC con las reglas reales (DST histórico) de la zona, o con la hora local media del lugar si la zona
    /// es <see cref="CivilTime.LocalMeanTime"/>.
    /// </summary>
    /// <param name="ambiguity">Sustituye a <see cref="Ambiguity"/> si se indica.</param>
    public DateTime ToUtc(AmbiguousTimePolicy? ambiguity = null) =>
        CivilTime.ToUtc(LocalDateTime, TimeZoneId, Location.Longitude, ambiguity ?? Ambiguity);
}
