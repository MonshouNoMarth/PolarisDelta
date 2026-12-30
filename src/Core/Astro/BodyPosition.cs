namespace PolarisDelta.Core.Astro;

/// <summary>
/// Posición eclíptica (en el zodiaco solicitado) y declinación ecuatorial de un cuerpo para un instante.
/// Ángulos en grados, velocidades en grados/día.
/// </summary>
public readonly struct BodyPosition
{
    public BodyPosition(
        CelestialBody body,
        double longitude,
        double latitude,
        double distanceAu,
        double longitudeSpeed,
        double declination)
    {
        Body = body;
        Longitude = longitude;
        Latitude = latitude;
        DistanceAu = distanceAu;
        LongitudeSpeed = longitudeSpeed;
        Declination = declination;
    }

    public CelestialBody Body { get; }

    /// <summary>Longitud eclíptica [0, 360).</summary>
    public double Longitude { get; }

    /// <summary>Latitud eclíptica.</summary>
    public double Latitude { get; }

    public double DistanceAu { get; }

    /// <summary>Velocidad en longitud (°/día). Negativa = retrógrado.</summary>
    public double LongitudeSpeed { get; }

    /// <summary>Declinación ecuatorial (independiente del zodiaco).</summary>
    public double Declination { get; }

    public bool IsRetrograde => LongitudeSpeed < 0;

    public ZodiacSign Sign => AngleMath.SignOf(Longitude);
}
