using System;

namespace PolarisDelta.Core.Astro;

/// <summary>Búsqueda de aspectos sin asignaciones: escribe en un <see cref="Span{T}"/> proporcionado.</summary>
public static class AspectCalculator
{
    /// <summary>
    /// Evalúa un par de posiciones. Si la separación cae dentro del orbe de varios aspectos se elige el de
    /// menor orbe.
    /// </summary>
    public static bool TryFind(in BodyPosition a, in BodyPosition b, ReadOnlySpan<AspectDefinition> definitions,
        out Aspect aspect)
    {
        double delta = AngleMath.Normalize180(b.Longitude - a.Longitude);
        double separation = Math.Abs(delta);

        int best = -1;
        double bestOrb = double.MaxValue;
        for (int i = 0; i < definitions.Length; i++)
        {
            double orb = Math.Abs(separation - definitions[i].Angle);
            if (orb <= definitions[i].MaxOrb && orb < bestOrb)
            {
                best = i;
                bestOrb = orb;
            }
        }

        if (best < 0)
        {
            aspect = default;
            return false;
        }

        // d(separación)/dt: la separación es |delta|, así que su derivada es sign(delta)·(vB − vA).
        double separationRate = delta >= 0
            ? b.LongitudeSpeed - a.LongitudeSpeed
            : a.LongitudeSpeed - b.LongitudeSpeed;
        double signedOrb = separation - definitions[best].Angle;
        // Aplicativo si el orbe con signo y su derivada tienen signos opuestos (|orbe| decrece).
        // Con orbe exactamente 0 el aspecto se considera separativo.
        bool applying = signedOrb * separationRate < 0;

        aspect = new Aspect(a.Body, b.Body, definitions[best].Type, definitions[best].Angle, separation, bestOrb,
            applying, definitions[best].MaxOrb);
        return true;
    }

    /// <summary>Aspectos entre todos los pares de <paramref name="positions"/>. Devuelve cuántos se escribieron.</summary>
    public static int FindWithin(ReadOnlySpan<BodyPosition> positions, ReadOnlySpan<AspectDefinition> definitions,
        Span<Aspect> destination)
    {
        int count = 0;
        for (int i = 0; i < positions.Length; i++)
        {
            for (int j = i + 1; j < positions.Length; j++)
            {
                if (count >= destination.Length) return count;
                if (TryFind(positions[i], positions[j], definitions, out Aspect aspect))
                    destination[count++] = aspect;
            }
        }

        return count;
    }

    /// <summary>
    /// Aspectos cruzados (p. ej. tránsitos <paramref name="moving"/> sobre natales <paramref name="fixedPositions"/>).
    /// <see cref="Aspect.First"/> es el cuerpo de <paramref name="moving"/>.
    /// </summary>
    public static int FindBetween(ReadOnlySpan<BodyPosition> moving, ReadOnlySpan<BodyPosition> fixedPositions,
        ReadOnlySpan<AspectDefinition> definitions, Span<Aspect> destination)
    {
        int count = 0;
        for (int i = 0; i < moving.Length; i++)
        {
            for (int j = 0; j < fixedPositions.Length; j++)
            {
                if (count >= destination.Length) return count;
                if (TryFind(moving[i], fixedPositions[j], definitions, out Aspect aspect))
                    destination[count++] = aspect;
            }
        }

        return count;
    }
}
