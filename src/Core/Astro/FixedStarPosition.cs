namespace PolarisDelta.Core.Astro;

public readonly struct FixedStarPosition
{
    public FixedStarPosition(string name, double longitude, double latitude, double declination)
    {
        Name = name;
        Longitude = longitude;
        Latitude = latitude;
        Declination = declination;
    }

    /// <summary>Nombre devuelto por Swiss Ephemeris (p. ej. <c>Regulus,alLeo</c>).</summary>
    public string Name { get; }

    public double Longitude { get; }

    public double Latitude { get; }

    public double Declination { get; }
}
