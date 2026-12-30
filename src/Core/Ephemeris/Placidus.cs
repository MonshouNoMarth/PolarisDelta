using System;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Ephemeris;

/// <summary>
/// Cúspides intermedias de Placidus por su definición: el punto de la eclíptica que ha recorrido un tercio (XI, III) o dos
/// tercios (XII, II) de su semiarco desde el meridiano. Sin asignaciones.
/// </summary>
/// <remarks>
/// La ascensión recta α de la cúspide cumple α = ARMC + k · (90° + DA) sobre el horizonte y α = ARMC + 180° − k · (90° − DA)
/// bajo él, con la diferencia ascensional sen DA = tan φ · tan δ y tan δ = tan ε · sen α. Fuera de los círculos polares
/// (|φ| &lt; 90° − ε) la derivada de DA respecto a α es menor que 1, así que con k ≤ 2/3 la iteración de punto fijo reduce el
/// error al menos a dos tercios en cada paso y siempre converge.
/// </remarks>
internal static class Placidus
{
    private const double DegToRad = Math.PI / 180.0;
    private const int MaxIterations = 100; // (2/3)^100 ≈ 2e-18
    private const double Tolerance = 1e-13; // radianes

    /// <summary>Longitud eclíptica (grados) del punto de la eclíptica con esa ascensión recta.</summary>
    public static double EclipticLongitude(double rightAscension, double obliquity)
    {
        double a = rightAscension * DegToRad;
        return AngleMath.Normalize360(Math.Atan2(Math.Sin(a), Math.Cos(a) * Math.Cos(obliquity * DegToRad)) / DegToRad);
    }

    /// <summary>Longitud tropical (grados) de la cúspide XI, XII, II o III, fuera de los círculos polares.</summary>
    public static double Cusp(int house, double armc, double latitude, double obliquity)
    {
        double k = house is 11 or 3 ? 1.0 / 3.0 : 2.0 / 3.0;
        bool above = house switch
        {
            11 or 12 => true,
            2 or 3 => false,
            _ => throw new ArgumentOutOfRangeException(nameof(house), house, "Solo XI, XII, II y III."),
        };
        double theta = armc * DegToRad;
        double factor = Math.Tan(latitude * DegToRad) * Math.Tan(obliquity * DegToRad);
        double alpha = above ? theta + k * Math.PI / 2 : theta + Math.PI - k * Math.PI / 2;
        for (int i = 0; i < MaxIterations; i++)
        {
            double difference = Math.Asin(Math.Clamp(factor * Math.Sin(alpha), -1, 1));
            double next = above
                ? theta + k * (Math.PI / 2 + difference)
                : theta + Math.PI - k * (Math.PI / 2 - difference);
            double change = Math.Abs(next - alpha);
            alpha = next;
            if (change < Tolerance) break;
        }

        return EclipticLongitude(alpha / DegToRad, obliquity);
    }
}
