using System;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Presentation.Selection;

/// <summary>
/// Cuerpo señalado en la rueda o la tabla. En bi-rueda, <see cref="Fixed"/> distingue el de la carta fija (anillo
/// interior, natal o fundacional) del cuerpo en tránsito del mismo nombre.
/// </summary>
public readonly record struct BodyRef(CelestialBody Body, bool Fixed)
{
    /// <summary>True si el aspecto toca este cuerpo. En bi-rueda <c>First</c> es el tránsito y <c>Second</c> el natal.</summary>
    public bool Touches(in Aspect aspect, bool biWheel) =>
        biWheel ? (Fixed ? aspect.Second == Body : aspect.First == Body) : aspect.First == Body || aspect.Second == Body;
}
