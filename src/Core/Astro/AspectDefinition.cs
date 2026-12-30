namespace PolarisDelta.Core.Astro;

/// <summary>Aspecto buscado: ángulo exacto y orbe máximo admitido (grados).</summary>
public readonly struct AspectDefinition
{
    public AspectDefinition(AspectType type, double angle, double maxOrb)
    {
        Type = type;
        Angle = angle;
        MaxOrb = maxOrb;
    }

    public AspectType Type { get; }

    public double Angle { get; }

    public double MaxOrb { get; }

    /// <summary>Aspectos mayores ptolemaicos con orbes estándar (8/8/7/7/5).</summary>
    public static readonly AspectDefinition[] Major =
    [
        new(AspectType.Conjunction, 0, 8),
        new(AspectType.Opposition, 180, 8),
        new(AspectType.Square, 90, 7),
        new(AspectType.Trine, 120, 7),
        new(AspectType.Sextile, 60, 5),
    ];
}
