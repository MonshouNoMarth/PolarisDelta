namespace PolarisDelta.Core.Modules;

/// <summary>Revolución lunar: carta del instante en que la Luna vuelve a su longitud natal (una cada ~27,3 días).</summary>
public sealed class LunarReturn
{
    internal LunarReturn(Chart chart, int index, double natalMoonLongitude, double residualArcsec, bool relocated)
    {
        Chart = chart;
        Index = index;
        NatalMoonLongitude = natalMoonLongitude;
        ResidualArcsec = residualArcsec;
        IsRelocated = relocated;
    }

    /// <summary>Carta del instante del retorno, con casas propias en el lugar elegido y en el zodiaco de la natal.</summary>
    public Chart Chart { get; }

    /// <summary>Número de la revolución: vueltas completas de la Luna desde el nacimiento (0 = el nacimiento).</summary>
    public int Index { get; }

    /// <summary>Longitud de la Luna natal (grados) a la que vuelve la Luna.</summary>
    public double NatalMoonLongitude { get; }

    /// <summary>Distancia de la Luna a su longitud natal en el instante hallado, en segundos de arco.</summary>
    public double ResidualArcsec { get; }

    /// <summary>La carta se levantó para un lugar distinto del natal.</summary>
    public bool IsRelocated { get; }

    public double JulianDayUt => Chart.JulianDayUt;
}
