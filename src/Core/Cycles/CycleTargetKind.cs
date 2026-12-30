namespace PolarisDelta.Core.Cycles;

/// <summary>Tipo de punto de referencia de un evento de ciclo.</summary>
public enum CycleTargetKind
{
    /// <summary>Otro cuerpo en tránsito (ciclo entre tránsitos).</summary>
    TransitBody,

    /// <summary>Cuerpo de la carta natal (longitud fija).</summary>
    NatalBody,

    /// <summary>Ascendente o Medio Cielo natal (longitud fija).</summary>
    NatalAngle,

    /// <summary>Comienzo de un signo en el zodiaco de la búsqueda (ingresión; longitud fija).</summary>
    SignIngress,
}
