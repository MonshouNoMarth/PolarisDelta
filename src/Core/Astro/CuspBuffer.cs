using System.Runtime.CompilerServices;

namespace PolarisDelta.Core.Astro;

/// <summary>Almacén en línea de 12 cúspides (sin asignación en el heap).</summary>
[InlineArray(12)]
internal struct CuspBuffer
{
    private double _element0;
}
