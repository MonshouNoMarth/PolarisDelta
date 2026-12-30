using System;
using Godot;

namespace PolarisDelta.Presentation.Wheel;

/// <summary>
/// Geometría de la rueda para un tamaño de control y una longitud de referencia (la que queda a la izquierda: el
/// Ascendente, o 0° si la carta no tiene casas). Todo en <c>double</c>; a <c>float</c> solo al devolver el punto.
/// </summary>
public readonly struct WheelGeometry
{
    private const double Deg = Math.PI / 180.0;

    /// <summary>Margen exterior para las etiquetas de los ángulos (AC, MC…).</summary>
    public const double Margin = 28.0;

    /// <summary>Radio mínimo con el que se dibuja la rueda.</summary>
    public const double MinRadius = 60.0;

    public WheelGeometry(Vector2 size, double reference)
    {
        Center = size / 2;
        Radius = Math.Min(size.X, size.Y) * 0.5 - Margin;
        Reference = reference;
    }

    public Vector2 Center { get; }

    public double Radius { get; }

    public double Reference { get; }

    public bool IsDrawable => Radius >= MinRadius;

    public int FontSize(double fraction) => Math.Max(8, (int)Math.Round(Radius * fraction));

    /// <summary>Ángulo de pantalla de Godot (radianes, horario desde +X) para una longitud eclíptica.</summary>
    public double ScreenAngle(double longitude) => -(180.0 + longitude - Reference) * Deg;

    public Vector2 Point(double longitude, double radius)
    {
        double theta = (180.0 + longitude - Reference) * Deg;
        return new Vector2((float)(Center.X + radius * Math.Cos(theta)), (float)(Center.Y - radius * Math.Sin(theta)));
    }

    /// <summary>
    /// Segmentos de un círculo de <paramref name="radius"/> px con flecha &lt; 0,1 px (a 400 px, 160 en lugar de un
    /// valor fijo de 256: el coste de <c>DrawArc</c> es proporcional).
    /// </summary>
    public static int CircleSegments(double radius) => Math.Clamp((int)(radius * 0.4), 48, 256);
}
