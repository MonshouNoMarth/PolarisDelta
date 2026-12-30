using System;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Modules;

/// <summary>
/// Mundana — País y Ciudad: carta levantada para unas coordenadas reales.
/// País: posiciones geocéntricas + casas en las coordenadas nacionales (normalmente la capital).
/// Ciudad: además, posiciones topocéntricas (paralaje del observador; relevante sobre todo para la Luna).
/// </summary>
public sealed class PlaceModule
{
    private readonly ChartCalculator _calculator;

    public PlaceModule(ChartCalculator calculator)
    {
        _calculator = calculator ?? throw new ArgumentNullException(nameof(calculator));
    }

    public Chart Country(DateTime utc, GeoLocation location, HouseSystem houseSystem, ZodiacSettings zodiac) =>
        _calculator.Calculate(new ChartRequest(utc)
        {
            Zodiac = zodiac,
            Location = location,
            HouseSystem = houseSystem,
        });

    public Chart City(DateTime utc, GeoLocation location, HouseSystem houseSystem, ZodiacSettings zodiac) =>
        _calculator.Calculate(new ChartRequest(utc)
        {
            Zodiac = zodiac,
            Location = location,
            HouseSystem = houseSystem,
            Topocentric = true,
        });
}
