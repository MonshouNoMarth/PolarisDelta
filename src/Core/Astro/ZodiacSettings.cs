namespace PolarisDelta.Core.Astro;

/// <summary>Sistema de referencia zodiacal: tropical, o sideral con una ayanamsa concreta.</summary>
public readonly struct ZodiacSettings : System.IEquatable<ZodiacSettings>
{
    public ZodiacSettings(ZodiacMode mode, Ayanamsa ayanamsa = Ayanamsa.Lahiri)
    {
        Mode = mode;
        Ayanamsa = ayanamsa;
    }

    public ZodiacMode Mode { get; }

    /// <summary>Solo se usa si <see cref="Mode"/> es <see cref="ZodiacMode.Sidereal"/>.</summary>
    public Ayanamsa Ayanamsa { get; }

    public bool IsSidereal => Mode == ZodiacMode.Sidereal;

    public static ZodiacSettings Tropical => new(ZodiacMode.Tropical);

    public static ZodiacSettings Sidereal(Ayanamsa ayanamsa) => new(ZodiacMode.Sidereal, ayanamsa);

    public bool Equals(ZodiacSettings other) =>
        Mode == other.Mode && (Mode == ZodiacMode.Tropical || Ayanamsa == other.Ayanamsa);

    public override bool Equals(object? obj) => obj is ZodiacSettings other && Equals(other);

    public override int GetHashCode() => IsSidereal ? 1000 + (int)Ayanamsa : 0;

    public static bool operator ==(ZodiacSettings left, ZodiacSettings right) => left.Equals(right);

    public static bool operator !=(ZodiacSettings left, ZodiacSettings right) => !left.Equals(right);
}
