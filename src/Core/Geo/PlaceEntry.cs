using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Geo;

/// <summary>Núcleo de población del catálogo GeoNames: coordenadas WGS84 y zona horaria IANA.</summary>
public readonly struct PlaceEntry
{
    public PlaceEntry(int geonameId, string name, string countryCode, double latitude, double longitude,
        int population, string timeZoneId)
    {
        GeonameId = geonameId;
        Name = name;
        CountryCode = countryCode;
        Latitude = latitude;
        Longitude = longitude;
        Population = population;
        TimeZoneId = timeZoneId;
    }

    public int GeonameId { get; }

    public string Name { get; }

    /// <summary>Código ISO 3166-1 alfa-2.</summary>
    public string CountryCode { get; }

    /// <summary>Latitud en grados, norte positiva.</summary>
    public double Latitude { get; }

    /// <summary>Longitud en grados, este positiva.</summary>
    public double Longitude { get; }

    public int Population { get; }

    /// <summary>Identificador IANA, p. ej. <c>Europe/Madrid</c>.</summary>
    public string TimeZoneId { get; }

    /// <summary>Ubicación al nivel del mar (GeoNames no aporta altitud en este conjunto).</summary>
    public GeoLocation Location => new(Latitude, Longitude);
}
