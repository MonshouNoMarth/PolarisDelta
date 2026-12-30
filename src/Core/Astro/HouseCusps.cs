using System;

namespace PolarisDelta.Core.Astro;

/// <summary>Cúspides I–XII y ángulos de una carta. Struct sin referencias al heap.</summary>
public readonly struct HouseCusps
{
    private readonly CuspBuffer _cusps;

    internal HouseCusps(
        HouseSystem system,
        in CuspBuffer cusps,
        double ascendant,
        double midheaven,
        double armc,
        double vertex)
    {
        System = system;
        _cusps = cusps;
        Ascendant = ascendant;
        Midheaven = midheaven;
        Armc = armc;
        Vertex = vertex;
    }

    public HouseSystem System { get; }

    public double Ascendant { get; }

    public double Midheaven { get; }

    public double Descendant => AngleMath.Normalize360(Ascendant + 180.0);

    public double ImumCoeli => AngleMath.Normalize360(Midheaven + 180.0);

    /// <summary>Ascensión recta del Medio Cielo (tiempo sidéreo local en grados).</summary>
    public double Armc { get; }

    public double Vertex { get; }

    /// <summary>Cúspide de la casa <paramref name="house"/> (1–12).</summary>
    public double this[int house]
    {
        get
        {
            if (house < 1 || house > 12)
                throw new ArgumentOutOfRangeException(nameof(house), house, "La casa debe estar entre 1 y 12.");
            return _cusps[house - 1];
        }
    }

    /// <summary>
    /// Casa (1–12) que contiene la longitud eclíptica dada, según los arcos entre cúspides consecutivas.
    /// </summary>
    public int HouseOf(double longitude)
    {
        double lon = AngleMath.Normalize360(longitude);
        for (int i = 0; i < 12; i++)
        {
            double start = _cusps[i];
            double end = _cusps[(i + 1) % 12];
            double arc = AngleMath.Normalize360(end - start);
            if (AngleMath.Normalize360(lon - start) < arc)
                return i + 1;
        }

        // Solo alcanzable con cúspides degeneradas (arcos nulos); devolver la más cercana por delante.
        return 1;
    }
}
