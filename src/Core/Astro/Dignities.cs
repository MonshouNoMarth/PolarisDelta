namespace PolarisDelta.Core.Astro;

/// <summary>Clasificación técnica de dignidades esenciales (regencias modernas para Urano, Neptuno, Plutón).</summary>
public static class Dignities
{
    public static EssentialDignity Of(CelestialBody body, ZodiacSign sign)
    {
        if (IsDomicile(body, sign)) return EssentialDignity.Domicile;
        if (Exaltation(body) is ZodiacSign exaltation && exaltation == sign) return EssentialDignity.Exaltation;
        if (IsDomicile(body, Opposite(sign))) return EssentialDignity.Detriment;
        if (Exaltation(body) is ZodiacSign exaltation2 && Opposite(exaltation2) == sign) return EssentialDignity.Fall;
        return EssentialDignity.None;
    }

    /// <summary>
    /// Cazimi (≤ 0°17') o combustión (≤ 8°30') respecto al Sol. Solo para la Luna y los planetas clásicos
    /// (Mercurio–Saturno); el Sol, los transaturninos y los puntos calculados no aplican.
    /// </summary>
    public static SolarProximity SolarProximityOf(in BodyPosition body, double sunLongitude)
    {
        if (body.Body is not (CelestialBody.Moon or CelestialBody.Mercury or CelestialBody.Venus
            or CelestialBody.Mars or CelestialBody.Jupiter or CelestialBody.Saturn))
            return SolarProximity.None;

        double distance = AngleMath.Separation(body.Longitude, sunLongitude);
        if (distance <= 17.0 / 60.0) return SolarProximity.Cazimi;
        if (distance <= 8.5) return SolarProximity.Combust;
        return SolarProximity.None;
    }

    private static ZodiacSign Opposite(ZodiacSign sign) => (ZodiacSign)(((int)sign + 6) % 12);

    private static bool IsDomicile(CelestialBody body, ZodiacSign sign) => body switch
    {
        CelestialBody.Sun => sign == ZodiacSign.Leo,
        CelestialBody.Moon => sign == ZodiacSign.Cancer,
        CelestialBody.Mercury => sign is ZodiacSign.Gemini or ZodiacSign.Virgo,
        CelestialBody.Venus => sign is ZodiacSign.Taurus or ZodiacSign.Libra,
        CelestialBody.Mars => sign is ZodiacSign.Aries or ZodiacSign.Scorpio,
        CelestialBody.Jupiter => sign is ZodiacSign.Sagittarius or ZodiacSign.Pisces,
        CelestialBody.Saturn => sign is ZodiacSign.Capricorn or ZodiacSign.Aquarius,
        CelestialBody.Uranus => sign == ZodiacSign.Aquarius,
        CelestialBody.Neptune => sign == ZodiacSign.Pisces,
        CelestialBody.Pluto => sign == ZodiacSign.Scorpio,
        _ => false,
    };

    private static ZodiacSign? Exaltation(CelestialBody body) => body switch
    {
        CelestialBody.Sun => ZodiacSign.Aries,
        CelestialBody.Moon => ZodiacSign.Taurus,
        CelestialBody.Mercury => ZodiacSign.Virgo,
        CelestialBody.Venus => ZodiacSign.Pisces,
        CelestialBody.Mars => ZodiacSign.Capricorn,
        CelestialBody.Jupiter => ZodiacSign.Cancer,
        CelestialBody.Saturn => ZodiacSign.Libra,
        _ => null,
    };
}
