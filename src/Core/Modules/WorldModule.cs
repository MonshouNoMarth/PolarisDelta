using System;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Modules;

/// <summary>Mundana — Mundial: posiciones geocéntricas y aspectos globales, sin lugar ni casas.</summary>
public sealed class WorldModule
{
    private readonly ChartCalculator _calculator;

    public WorldModule(ChartCalculator calculator)
    {
        _calculator = calculator ?? throw new ArgumentNullException(nameof(calculator));
    }

    public Chart Snapshot(DateTime utc, ZodiacSettings zodiac) =>
        _calculator.Calculate(new ChartRequest(utc) { Zodiac = zodiac });
}
