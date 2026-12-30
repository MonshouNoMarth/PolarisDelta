using System;

namespace PolarisDelta.Core.Astro;

/// <summary>Posición geográfica del observador. Latitud norte y longitud este positivas, en grados.</summary>
public readonly struct GeoLocation
{
    public GeoLocation(double latitude, double longitude, double altitudeMeters = 0)
    {
        if (double.IsNaN(latitude) || latitude < -90 || latitude > 90)
            throw new ArgumentOutOfRangeException(nameof(latitude), latitude, "La latitud debe estar en [-90, 90].");
        if (double.IsNaN(longitude) || longitude < -180 || longitude > 180)
            throw new ArgumentOutOfRangeException(nameof(longitude), longitude, "La longitud debe estar en [-180, 180].");
        if (double.IsNaN(altitudeMeters))
            throw new ArgumentOutOfRangeException(nameof(altitudeMeters));

        Latitude = latitude;
        Longitude = longitude;
        AltitudeMeters = altitudeMeters;
    }

    public double Latitude { get; }

    public double Longitude { get; }

    public double AltitudeMeters { get; }
}
