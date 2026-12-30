using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Modules;
using PolarisDelta.Core.Timeline;

namespace PolarisDelta.Core.Progressions;

/// <summary>
/// Progresiones secundarias de una carta natal: un día de efemérides después del nacimiento por cada año trópico de vida.
/// Los ángulos se progresan por <b>arco solar en longitud</b>: el medio cielo avanza lo que el Sol progresado
/// (MC = MC natal + Sol progresado − Sol natal, en el zodiaco de la carta) y el ascendente y las cúspides se levantan de
/// ese medio cielo en la latitud natal con la oblicuidad verdadera del día progresado.
/// </summary>
/// <remarks>
/// <see cref="Calculate"/> llama a Swiss Ephemeris (acción puntual). <see cref="TryApplyAngles"/> sirve al bucle por frame:
/// usa una tabla de oblicuidad construida una vez y no asigna.
/// </remarks>
public sealed class SecondaryProgressions
{
    /// <summary>Año trópico medio (días): la clave «un día por año».</summary>
    public const double TropicalYear = 365.24219;

    /// <summary>Años de vida (antes y después del nacimiento) que cubre la tabla de oblicuidad de <see cref="TryApplyAngles"/>.</summary>
    public const double MinAgeYears = -4;
    public const double MaxAgeYears = 160;

    private const double ObliquityStep = 2.0;
    private const double DegToRad = Math.PI / 180.0;

    private readonly ChartCalculator _calculator;
    private readonly double _natalSun;
    private readonly double _natalMidheaven;
    private readonly double _latitude;
    private readonly bool _swapsMidheaven;
    private readonly double _tableStart;
    private readonly double[] _obliquity;

    /// <param name="natal">Carta natal geocéntrica con Sol, lugar y casas.</param>
    public SecondaryProgressions(ChartCalculator calculator, Chart natal)
    {
        ArgumentNullException.ThrowIfNull(calculator);
        ArgumentNullException.ThrowIfNull(natal);
        if (!natal.TryGet(CelestialBody.Sun, out ChartPoint sun))
            throw new ArgumentException("La carta natal no incluye el Sol.", nameof(natal));
        if (natal.Request.Topocentric)
            throw new ArgumentException("Las progresiones se calculan sobre una natal geocéntrica.", nameof(natal));
        if (natal.Houses is not HouseCusps houses || natal.Request.Location is not GeoLocation place)
            throw new ArgumentException("La carta natal no tiene lugar ni casas.", nameof(natal));

        _calculator = calculator;
        Natal = natal;
        _natalSun = sun.Position.Longitude;
        // Medio cielo natal: el de la carta, salvo dentro de los círculos polares, donde Swiss Ephemeris da en algunos
        // sistemas (Regiomontano, Campano, Topocéntrico) el punto opuesto al que culmina. El arco solar se suma al meridiano.
        EphemerisService ephemeris = calculator.Ephemeris;
        double natalAyanamsa = natal.Request.Zodiac.IsSidereal ? ephemeris.GetAyanamsa(natal.JulianDayUt, natal.Request.Zodiac.Ayanamsa) : 0;
        double culminating = MidheavenOf(houses.Armc, ephemeris.TrueObliquity(natal.JulianDayUt)) - natalAyanamsa;
        _natalMidheaven = Math.Abs(AngleMath.Normalize180(houses.Midheaven - culminating)) > 90
            ? AngleMath.Normalize360(houses.Midheaven + 180)
            : houses.Midheaven;

        _latitude = place.Latitude;
        _swapsMidheaven = (natal.Request.HouseSystem ?? houses.System)
            is HouseSystem.Regiomontanus or HouseSystem.Campanus or HouseSystem.Topocentric;

        // Dos muestras de margen a cada lado para el interpolador de cuatro puntos.
        _tableStart = natal.JulianDayUt + MinAgeYears - 2 * ObliquityStep;
        int count = (int)Math.Ceiling((MaxAgeYears - MinAgeYears) / ObliquityStep) + 5;
        _obliquity = new double[count];
        for (int i = 0; i < count; i++)
            _obliquity[i] = calculator.Ephemeris.TrueObliquity(_tableStart + i * ObliquityStep);
    }

    public Chart Natal { get; }

    /// <summary>Día progresado (día juliano UT) que corresponde a un instante real.</summary>
    public double ProgressedJulianDay(double targetJulianDayUt) =>
        Natal.JulianDayUt + (targetJulianDayUt - Natal.JulianDayUt) / TropicalYear;

    /// <summary>Instante real (día juliano UT) al que corresponde un día progresado.</summary>
    public double TargetJulianDay(double progressedJulianDayUt) =>
        Natal.JulianDayUt + (progressedJulianDayUt - Natal.JulianDayUt) * TropicalYear;

    /// <summary>Carta progresada para un instante real, con la efeméride en el día progresado. Asigna.</summary>
    /// <exception cref="EphemerisException">Día progresado fuera de la efeméride o casas sin solución (círculo polar).</exception>
    public ProgressedChart Calculate(double targetJulianDayUt)
    {
        if (!double.IsFinite(targetJulianDayUt))
            throw new ArgumentException("Instante no válido.", nameof(targetJulianDayUt));

        EphemerisService ephemeris = _calculator.Ephemeris;
        ChartRequest natal = Natal.Request;
        double day = ProgressedJulianDay(targetJulianDayUt);
        Chart chart = _calculator.Calculate(new ChartRequest(ephemeris.JulianDayUtToUtc(day))
        {
            Zodiac = natal.Zodiac,
            Bodies = natal.Bodies,
            AspectBodies = natal.AspectBodies,
            Aspects = natal.Aspects,
        }, day);
        if (!chart.TryGet(CelestialBody.Sun, out ChartPoint sun))
            throw new EphemerisException("No se pudo calcular el Sol progresado.");

        double jd = chart.JulianDayUt;
        double ayanamsa = natal.Zodiac.IsSidereal ? ephemeris.GetAyanamsa(jd, natal.Zodiac.Ayanamsa) : 0;
        double obliquity = ephemeris.TrueObliquity(jd);
        double midheaven = AngleMath.Normalize360(_natalMidheaven + sun.Position.Longitude - _natalSun);
        double armc = RightAscensionOfMidheaven(midheaven + ayanamsa, obliquity);
        HouseCusps houses = ephemeris.CalculateHousesFromArmc(armc, _latitude, obliquity,
            natal.HouseSystem ?? Natal.Houses!.Value.System, ayanamsa);
        return new ProgressedChart(chart, houses, targetJulianDayUt,
            AngleMath.Normalize180(sun.Position.Longitude - _natalSun), obliquity);
    }

    /// <summary>
    /// Bucle por frame: escribe en <paramref name="progressed"/> (el cielo del día progresado, en el zodiaco de la natal) su
    /// ascendente y medio cielo progresados. No llama a Swiss Ephemeris ni asigna.
    /// </summary>
    /// <returns>False (y el frame queda sin ángulos progresados) si falta el Sol o la edad queda fuera de la tabla.</returns>
    public bool TryApplyAngles(ChartFrame progressed)
    {
        ArgumentNullException.ThrowIfNull(progressed);
        if (!progressed.TryGet(CelestialBody.Sun, out BodyPosition sun) || !TryObliquity(progressed.JulianDayUt, out double obliquity))
        {
            progressed.SetProgressedAngles(false, 0, 0);
            return false;
        }

        double ayanamsa = progressed.Zodiac.IsSidereal ? progressed.AyanamsaValue : 0;
        double midheaven = AngleMath.Normalize360(_natalMidheaven + sun.Longitude - _natalSun);
        double armc = RightAscensionOfMidheaven(midheaven + ayanamsa, obliquity);
        double ascendant = AscendantOf(armc, _latitude, obliquity);
        // Convención de Swiss Ephemeris dentro de los círculos polares: el ascendente es el cruce del horizonte que queda al
        // este del meridiano y, en los sistemas que parten del horizonte, el medio cielo lo acompaña.
        if (AngleMath.Normalize180(ascendant - (midheaven + ayanamsa)) < 0)
        {
            ascendant += 180;
            if (_swapsMidheaven) midheaven = AngleMath.Normalize360(midheaven + 180);
        }

        progressed.SetProgressedAngles(true, AngleMath.Normalize360(ascendant - ayanamsa), midheaven);
        return true;
    }

    /// <summary>Oblicuidad verdadera interpolada de la tabla (error &lt; 0,01").</summary>
    internal bool TryObliquity(double jdUt, out double obliquity)
    {
        double position = (jdUt - _tableStart) / ObliquityStep;
        int k = (int)Math.Floor(position);
        if (!(position >= 1) || k + 2 >= _obliquity.Length)
        {
            obliquity = 0;
            return false;
        }

        obliquity = Interpolation.Lagrange4(_obliquity[k - 1], _obliquity[k], _obliquity[k + 1], _obliquity[k + 2],
            position - k, ObliquityStep, out _);
        return true;
    }

    /// <summary>Ascensión recta (grados) del punto de la eclíptica de longitud tropical <paramref name="longitude"/>.</summary>
    internal static double RightAscensionOfMidheaven(double longitude, double obliquity)
    {
        double l = longitude * DegToRad;
        return AngleMath.Normalize360(Math.Atan2(Math.Sin(l) * Math.Cos(obliquity * DegToRad), Math.Cos(l)) / DegToRad);
    }

    /// <summary>Longitud tropical (grados) del punto de la eclíptica que culmina con ese ARMC.</summary>
    internal static double MidheavenOf(double armc, double obliquity)
    {
        double theta = armc * DegToRad;
        return AngleMath.Normalize360(Math.Atan2(Math.Sin(theta), Math.Cos(theta) * Math.Cos(obliquity * DegToRad)) / DegToRad);
    }

    /// <summary>
    /// Ascendente tropical (grados) para un ARMC, una latitud y una oblicuidad: el punto de la eclíptica que cruza el
    /// horizonte por el este. Dentro de los círculos polares Swiss Ephemeris da el opuesto si este queda al oeste del meridiano.
    /// </summary>
    internal static double AscendantOf(double armc, double latitude, double obliquity)
    {
        double theta = armc * DegToRad;
        double eps = obliquity * DegToRad;
        double y = Math.Cos(theta);
        double x = -(Math.Sin(theta) * Math.Cos(eps) + Math.Tan(latitude * DegToRad) * Math.Sin(eps));
        return AngleMath.Normalize360(Math.Atan2(y, x) / DegToRad);
    }
}
