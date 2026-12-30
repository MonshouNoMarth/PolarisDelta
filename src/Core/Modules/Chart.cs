using System;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Modules;

/// <summary>Resultado completo de una carta.</summary>
public sealed class Chart
{
    internal Chart(ChartRequest request, double julianDayUt, ChartPoint[] points, HouseCusps? houses,
        Aspect[] aspects, double? partOfFortune, bool? isDayChart, FixedStarPosition[] fixedStars,
        FixedStarPosition[] royalStars, string[] unavailable)
    {
        Request = request;
        JulianDayUt = julianDayUt;
        Points = points;
        Houses = houses;
        Aspects = aspects;
        PartOfFortune = partOfFortune;
        IsDayChart = isDayChart;
        FixedStars = fixedStars;
        RoyalStars = royalStars;
        Unavailable = unavailable;
    }

    public ChartRequest Request { get; }

    public DateTime Utc => Request.Utc;

    public double JulianDayUt { get; }

    public ChartPoint[] Points { get; }

    public HouseCusps? Houses { get; }

    /// <summary>Ordenados de menor a mayor orbe.</summary>
    public Aspect[] Aspects { get; }

    public double? PartOfFortune { get; }

    public bool? IsDayChart { get; }

    public FixedStarPosition[] FixedStars { get; }

    /// <summary>
    /// Estrellas Reales de Persia en el orden de <see cref="Stars.RoyalStars.Names"/> (Aldebarán, Régulo, Antares,
    /// Fomalhaut); vacío si la consulta no las pidió. Las que fallen aparecen en <see cref="Unavailable"/>.
    /// </summary>
    public FixedStarPosition[] RoyalStars { get; }

    /// <summary>Cuerpos o estrellas que no se pudieron calcular, con el mensaje de Swiss Ephemeris.</summary>
    public string[] Unavailable { get; }

    public bool TryGet(CelestialBody body, out ChartPoint point)
    {
        foreach (ChartPoint p in Points)
        {
            if (p.Position.Body == body)
            {
                point = p;
                return true;
            }
        }

        point = default;
        return false;
    }
}
