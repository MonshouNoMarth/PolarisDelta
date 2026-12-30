using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Tests;

internal sealed record RefPosition(CelestialBody Body, ZodiacSettings Zodiac, bool Topocentric, double Longitude,
    double Latitude, double Speed, double Declination);

internal sealed record RefHouses(HouseSystem System, ZodiacSettings Zodiac, double[] Cusps, double Ascendant,
    double Midheaven, double Armc, double Vertex);

internal sealed record RefStar(string Name, double Longitude, double Latitude, double Declination);

internal sealed record ReferenceCase(string Name, int Year, int Month, int Day, double HourUt, GeoLocation Location,
    RefPosition[] Positions, RefHouses[] Houses, RefStar[] Stars)
{
    public override string ToString() => Name;
}
