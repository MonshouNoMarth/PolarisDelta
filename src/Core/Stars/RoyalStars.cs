using System;

namespace PolarisDelta.Core.Stars;

/// <summary>
/// Las cuatro Estrellas Reales de Persia: Aldebarán (α Tau), Régulo (α Leo), Antares (α Sco) y Fomalhaut (α PsA).
/// Hacia el 3000 a. C. estaban cerca de los dos equinoccios y los dos solsticios; la tradición persa las llamaba
/// guardianes del Este, Norte, Oeste y Sur. Aquí solo se calculan sus posiciones (Swiss Ephemeris).
/// </summary>
public static class RoyalStars
{
    /// <summary>Número de estrellas reales.</summary>
    public const int Count = 4;

    /// <summary>Nombres tradicionales en <c>sefstars.txt</c>, en el orden Este, Norte, Oeste, Sur.</summary>
    public static readonly string[] Names = ["Aldebaran", "Regulus", "Antares", "Fomalhaut"];

    /// <summary>Designación de Bayer en <c>sefstars.txt</c>, en el mismo orden que <see cref="Names"/>.</summary>
    public static readonly string[] Nomenclatures = ["alTau", "alLeo", "alSco", "alPsA"];

    /// <summary>Índice (0–3) de la estrella real con esa designación de <c>sefstars.txt</c>; −1 si no lo es.</summary>
    public static int IndexOfNomenclature(ReadOnlySpan<char> nomenclature)
    {
        for (int i = 0; i < Nomenclatures.Length; i++)
        {
            if (nomenclature.SequenceEqual(Nomenclatures[i])) return i;
        }

        return -1;
    }

    /// <summary>
    /// Índice (0–3) de la estrella real de un nombre devuelto por Swiss Ephemeris (<c>Regulus,alLeo</c>) o de una
    /// designación sola; −1 si no lo es.
    /// </summary>
    public static int IndexOfSwissName(ReadOnlySpan<char> name)
    {
        int comma = name.IndexOf(',');
        return IndexOfNomenclature(comma >= 0 ? name[(comma + 1)..].Trim() : name.Trim());
    }
}
