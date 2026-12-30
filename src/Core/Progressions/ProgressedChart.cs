using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Modules;

namespace PolarisDelta.Core.Progressions;

/// <summary>
/// Carta progresada secundaria para un instante: posiciones del día progresado y casas levantadas desde el medio cielo
/// progresado por arco solar en la latitud natal.
/// </summary>
public sealed class ProgressedChart
{
    internal ProgressedChart(Chart chart, in HouseCusps houses, double targetJulianDayUt, double solarArc, double obliquity)
    {
        Chart = chart;
        Houses = houses;
        TargetJulianDayUt = targetJulianDayUt;
        SolarArc = solarArc;
        Obliquity = obliquity;
    }

    /// <summary>Posiciones y aspectos en el día progresado, en el zodiaco de la natal. No lleva casas: ver <see cref="Houses"/>.</summary>
    public Chart Chart { get; }

    /// <summary>Cúspides y ángulos progresados, en el zodiaco y el sistema de casas de la natal.</summary>
    public HouseCusps Houses { get; }

    /// <summary>Instante real (día juliano UT) para el que se progresa.</summary>
    public double TargetJulianDayUt { get; }

    /// <summary>Día progresado (día juliano UT): natal + (instante − natal) / año trópico.</summary>
    public double ProgressedJulianDayUt => Chart.JulianDayUt;

    /// <summary>Sol progresado − Sol natal (grados, −180 a 180), en el zodiaco de la natal.</summary>
    public double SolarArc { get; }

    /// <summary>Oblicuidad verdadera de la eclíptica (grados) en el día progresado, con la que se levantan las casas.</summary>
    public double Obliquity { get; }
}
