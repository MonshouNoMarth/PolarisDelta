namespace PolarisDelta.Core.Eclipses;

/// <summary>Tipo de eclipse (el más fuerte que se da en algún lugar de la Tierra).</summary>
public enum EclipseType
{
    /// <summary>Solar o lunar total.</summary>
    Total,

    /// <summary>Solar anular.</summary>
    Annular,

    /// <summary>Solar híbrido (anular-total).</summary>
    Hybrid,

    /// <summary>Solar o lunar parcial.</summary>
    Partial,

    /// <summary>Lunar penumbral.</summary>
    Penumbral,
}
