using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Modules;

/// <summary>Revolución solar: carta del instante en que el Sol vuelve a su longitud natal.</summary>
public sealed class SolarReturn
{
    internal SolarReturn(Chart chart, int age, double natalSunLongitude, double residualArcsec, bool relocated)
    {
        Chart = chart;
        Age = age;
        NatalSunLongitude = natalSunLongitude;
        ResidualArcsec = residualArcsec;
        IsRelocated = relocated;
    }

    /// <summary>Carta del instante del retorno, con casas propias en el lugar elegido y en el zodiaco de la natal.</summary>
    public Chart Chart { get; }

    /// <summary>Número de la revolución: años cumplidos (0 = el nacimiento).</summary>
    public int Age { get; }

    /// <summary>Longitud del Sol natal (grados) a la que vuelve el Sol.</summary>
    public double NatalSunLongitude { get; }

    /// <summary>Distancia del Sol a su longitud natal en el instante hallado, en segundos de arco.</summary>
    public double ResidualArcsec { get; }

    /// <summary>La carta se levantó para un lugar distinto del natal.</summary>
    public bool IsRelocated { get; }

    public double JulianDayUt => Chart.JulianDayUt;
}
