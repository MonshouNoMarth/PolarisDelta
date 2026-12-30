namespace PolarisDelta.Presentation.Wheel;

/// <summary>Radios de los anillos de la rueda (px) para un radio exterior y un tipo de carta.</summary>
public readonly struct WheelRings
{
    public WheelRings(double radius, bool biWheel, bool houses)
    {
        Outer = radius;
        Signs = radius * 0.885;
        Split = biWheel ? radius * 0.735 : -1;
        PlanetsInner = biWheel ? radius * 0.585 : (houses ? radius * 0.62 : radius * 0.60);
        Aspects = houses ? PlanetsInner - radius * (biWheel ? 0.085 : 0.10) : PlanetsInner;
    }

    /// <summary>Borde exterior del anillo de signos.</summary>
    public double Outer { get; }

    /// <summary>Borde interior del anillo de signos (exterior de los cuerpos).</summary>
    public double Signs { get; }

    /// <summary>Separación entre tránsitos y carta fija en bi-rueda; −1 en rueda simple.</summary>
    public double Split { get; }

    /// <summary>Borde interior del anillo de cuerpos.</summary>
    public double PlanetsInner { get; }

    /// <summary>Radio del disco de aspectos.</summary>
    public double Aspects { get; }
}
