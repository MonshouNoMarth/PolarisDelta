using System;

namespace PolarisDelta.Presentation.Selection;

/// <summary>
/// Cuerpo bajo el puntero y cuerpo fijado con un clic, compartidos por la rueda y la tabla para que una resalte lo
/// que se señala en la otra. <see cref="Changed"/> solo se emite cuando cambia algo (no por frame).
/// </summary>
public sealed class ChartSelection
{
    /// <summary>Cuerpo bajo el puntero (rueda o fila de la tabla).</summary>
    public BodyRef? Hovered { get; private set; }

    /// <summary>Cuerpo fijado con un clic; se conserva al apartar el puntero.</summary>
    public BodyRef? Pinned { get; private set; }

    /// <summary>El que se resalta: el señalado y, si no hay, el fijado.</summary>
    public BodyRef? Active => Hovered ?? Pinned;

    public event Action? Changed;

    public void SetHovered(BodyRef? body)
    {
        if (Hovered == body) return;
        Hovered = body;
        Changed?.Invoke();
    }

    /// <summary>Clic: fija el cuerpo; sobre el ya fijado (o en vacío) lo suelta.</summary>
    public void TogglePinned(BodyRef? body)
    {
        BodyRef? next = body == Pinned ? null : body;
        if (Pinned == next) return;
        Pinned = next;
        Changed?.Invoke();
    }

    public void Clear()
    {
        if (Hovered is null && Pinned is null) return;
        Hovered = null;
        Pinned = null;
        Changed?.Invoke();
    }
}
