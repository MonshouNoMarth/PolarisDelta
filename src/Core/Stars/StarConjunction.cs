using System;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Stars;

/// <summary>Conjunción de una estrella con los cuerpos de una carta. Sin asignaciones.</summary>
public static class StarConjunction
{
    /// <summary>Orbe por defecto de la conjunción con una estrella fija (grados).</summary>
    public const double DefaultOrb = 1.0;

    /// <summary>
    /// Índice del cuerpo de <paramref name="bodies"/> más cercano en longitud a <paramref name="longitude"/> si está a
    /// <paramref name="maxOrb"/> grados o menos (orbe en <paramref name="orb"/>); −1 si ninguno.
    /// </summary>
    public static int Nearest(ReadOnlySpan<BodyPosition> bodies, double longitude, double maxOrb, out double orb)
    {
        int best = -1;
        orb = maxOrb;
        for (int b = 0; b < bodies.Length; b++)
        {
            double d = AngleMath.Separation(bodies[b].Longitude, longitude);
            if (d > orb) continue;
            orb = d;
            best = b;
        }

        if (best < 0) orb = double.NaN;
        return best;
    }
}
