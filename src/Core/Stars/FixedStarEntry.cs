namespace PolarisDelta.Core.Stars;

/// <summary>Un objeto de <c>sefstars.txt</c> (una designación; los nombres repetidos se reúnen en uno).</summary>
public readonly struct FixedStarEntry
{
    public FixedStarEntry(string name, string nomenclature, string alternateNames, double magnitude, int royalIndex)
    {
        Name = name;
        Nomenclature = nomenclature;
        AlternateNames = alternateNames;
        Magnitude = magnitude;
        RoyalIndex = royalIndex;
    }

    /// <summary>Primer nombre tradicional del fichero; vacío si solo tiene designación (p. ej. <c>deAnd</c>).</summary>
    public string Name { get; }

    /// <summary>Designación de <c>sefstars.txt</c> (Bayer o Flamsteed abreviada: <c>alTau</c>, <c>109Vir</c>, <c>M31</c>).</summary>
    public string Nomenclature { get; }

    /// <summary>Otros nombres tradicionales con la misma designación, separados por «, » (p. ej. Rohini); vacío si no hay.</summary>
    public string AlternateNames { get; }

    /// <summary>Magnitud visual V; <see cref="double.NaN"/> si el fichero no la da (999.99: galaxias, cúmulos, centros; o puntos de referencia como el polo galáctico).</summary>
    public double Magnitude { get; }

    /// <summary>Índice en <see cref="RoyalStars"/> (0–3) o −1 si no es una de las cuatro Estrellas Reales.</summary>
    public int RoyalIndex { get; }

    public bool IsRoyal => RoyalIndex >= 0;
}
