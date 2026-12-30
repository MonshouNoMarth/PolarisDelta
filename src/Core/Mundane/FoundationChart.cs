using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Storage;

namespace PolarisDelta.Core.Mundane;

/// <summary>
/// Carta fundacional de la biblioteca de País: acontecimiento con fecha oficial documentada y lugar. La hora no
/// consta en los documentos, así que la carta se levanta a mediodía de hora local media (<see cref="CivilTime.LocalMeanTime"/>):
/// casas, ángulos y la Luna (±6,5° en medio día) son orientativos.
/// </summary>
public sealed class FoundationChart
{
    /// <summary>Hora de cálculo cuando la hora no consta: mediodía local medio.</summary>
    public static readonly TimeSpan UnknownTimeNoon = TimeSpan.FromHours(12);

    public FoundationChart(string key, string countryCode, DateOnly documentDate, bool julianCalendar, int geonameId,
        string placeName, double latitude, double longitude, string eventName, string document)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);
        ArgumentException.ThrowIfNullOrWhiteSpace(countryCode);
        ArgumentException.ThrowIfNullOrWhiteSpace(eventName);
        if (double.IsNaN(latitude) || latitude is < -90 or > 90) throw new ArgumentOutOfRangeException(nameof(latitude));
        if (double.IsNaN(longitude) || longitude is < -180 or > 180) throw new ArgumentOutOfRangeException(nameof(longitude));
        Key = key;
        CountryCode = countryCode;
        DocumentDate = documentDate;
        JulianCalendar = julianCalendar;
        Date = julianCalendar
            ? DateOnly.FromDateTime(JulianDate.JulianCalendarToGregorian(documentDate.Year, documentDate.Month,
                documentDate.Day))
            : documentDate;
        if (Date.Year is < 1201 or > 2399)
            throw new ArgumentOutOfRangeException(nameof(documentDate), "Fuera de las efemérides instaladas (1201–2399).");
        GeonameId = geonameId;
        PlaceName = placeName;
        Latitude = latitude;
        Longitude = longitude;
        EventName = eventName;
        Document = document;
    }

    /// <summary>Clave estable (p. ej. «us-1776»).</summary>
    public string Key { get; }

    /// <summary>ISO 3166-1 alfa-2.</summary>
    public string CountryCode { get; }

    /// <summary>Fecha tal como figura en el documento (en <see cref="JulianCalendar"/> si procede).</summary>
    public DateOnly DocumentDate { get; }

    /// <summary>La fecha del documento está en calendario juliano.</summary>
    public bool JulianCalendar { get; }

    /// <summary>Fecha en el gregoriano proléptico (la que usa toda la aplicación).</summary>
    public DateOnly Date { get; }

    /// <summary>Lugar en GeoNames (0 si no figura en el catálogo).</summary>
    public int GeonameId { get; }

    public string PlaceName { get; }

    public double Latitude { get; }

    public double Longitude { get; }

    public string EventName { get; }

    /// <summary>Documento o acto que fija la fecha.</summary>
    public string Document { get; }

    /// <summary>Instante de cálculo: mediodía de hora local media del lugar, en UTC.</summary>
    public DateTime ToUtc() => CivilTime.ToUtc(Date.ToDateTime(TimeOnly.FromTimeSpan(UnknownTimeNoon)),
        CivilTime.LocalMeanTime, Longitude);

    /// <summary>
    /// Carta para los cálculos de natal y tránsitos: hora local media (<c>LMT</c>) a mediodía, altitud 0. No se guarda
    /// en la base de cartas (<see cref="SavedChart.Id"/> = 0).
    /// </summary>
    public SavedChart ToSavedChart() => new(0, EventName, Date.ToDateTime(TimeOnly.FromTimeSpan(UnknownTimeNoon)),
        CivilTime.LocalMeanTime, PlaceName, CountryCode, Latitude, Longitude, 0, GeonameId);
}
