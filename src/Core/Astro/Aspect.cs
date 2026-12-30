namespace PolarisDelta.Core.Astro;

/// <summary>Aspecto detectado entre dos cuerpos.</summary>
public readonly struct Aspect
{
    public Aspect(CelestialBody first, CelestialBody second, AspectType type, double exactAngle, double separation,
        double orb, bool isApplying, double maxOrb)
    {
        First = first;
        Second = second;
        Type = type;
        ExactAngle = exactAngle;
        Separation = separation;
        Orb = orb;
        IsApplying = isApplying;
        MaxOrb = maxOrb;
    }

    public CelestialBody First { get; }

    public CelestialBody Second { get; }

    public AspectType Type { get; }

    /// <summary>Ángulo exacto del aspecto (0, 60, 90, 120, 180).</summary>
    public double ExactAngle { get; }

    /// <summary>Separación angular real entre ambos cuerpos, en [0, 180].</summary>
    public double Separation { get; }

    /// <summary>Distancia al aspecto exacto: |separación − ángulo exacto|.</summary>
    public double Orb { get; }

    /// <summary>True si el orbe está disminuyendo (aplicativo); false si aumenta (separativo).</summary>
    public bool IsApplying { get; }

    /// <summary>Orbe máximo admitido por la definición que lo detectó (grados).</summary>
    public double MaxOrb { get; }

    /// <summary>Exactitud en [0, 1]: 1 = aspecto exacto, 0 = en el límite del orbe.</summary>
    public double Exactness => MaxOrb > 0 ? 1.0 - System.Math.Clamp(Orb / MaxOrb, 0.0, 1.0) : 1.0;
}
