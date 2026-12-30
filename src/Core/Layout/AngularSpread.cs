using System;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Layout;

/// <summary>
/// Anti-solapamiento de glifos sobre un anillo: separa ángulos que quedan a menos de un hueco mínimo,
/// conservando el orden circular y desplazando cada grupo lo mínimo alrededor de su centro. Sin asignaciones.
/// </summary>
public static class AngularSpread
{
    /// <summary>
    /// Escribe en <paramref name="result"/> los ángulos de dibujo (grados) para <paramref name="angles"/>.
    /// Si los elementos no caben con <paramref name="minGap"/> se reduce el hueco a 360/n.
    /// <paramref name="order"/> es un buffer auxiliar de al menos n enteros.
    /// </summary>
    public static void Spread(ReadOnlySpan<double> angles, double minGap, Span<double> result, Span<int> order)
    {
        int n = angles.Length;
        if (result.Length < n || order.Length < n)
            throw new ArgumentException("Los buffers deben tener al menos tantos elementos como ángulos.");
        if (n == 0) return;
        if (minGap * n > 360.0) minGap = 360.0 / n;

        // Orden por ángulo (inserción; n pequeño).
        for (int i = 0; i < n; i++)
        {
            order[i] = i;
            result[i] = AngleMath.Normalize360(angles[i]);
        }

        for (int i = 1; i < n; i++)
        {
            int current = order[i];
            int j = i - 1;
            while (j >= 0 && result[order[j]] > result[current])
            {
                order[j + 1] = order[j];
                j--;
            }

            order[j + 1] = current;
        }

        if (n == 1) return;

        // Relajación: cada par contiguo (circular) demasiado cercano se separa simétricamente. Los ángulos se
        // trabajan desenrollados (crecientes) para no perder el orden al cruzar 0°.
        Span<double> unwrapped = n <= 64 ? stackalloc double[n] : new double[n];
        for (int i = 0; i < n; i++)
            unwrapped[i] = result[order[i]];

        const double epsilon = 1e-9;
        for (int iteration = 0; iteration < 400; iteration++)
        {
            bool moved = false;
            for (int i = 0; i < n; i++)
            {
                int next = i + 1;
                double a = unwrapped[i];
                double b = next < n ? unwrapped[next] : unwrapped[0] + 360.0;
                double gap = b - a;
                if (gap >= minGap - epsilon) continue;

                double push = (minGap - gap) / 2;
                unwrapped[i] -= push;
                if (next < n) unwrapped[next] += push;
                else unwrapped[0] += push;
                moved = true;
            }

            if (!moved) break;
        }

        for (int i = 0; i < n; i++)
            result[order[i]] = AngleMath.Normalize360(unwrapped[i]);
    }
}
