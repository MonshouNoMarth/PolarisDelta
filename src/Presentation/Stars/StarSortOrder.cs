namespace PolarisDelta.Presentation.Stars;

/// <summary>Orden de la lista de estrellas fijas.</summary>
public enum StarSortOrder
{
    /// <summary>Por longitud eclíptica en el zodiaco elegido (0° Aries → 360°).</summary>
    Longitude,

    /// <summary>De la más brillante a la más débil (magnitud V).</summary>
    Magnitude,

    /// <summary>Alfabético por nombre (o designación).</summary>
    Name,
}
