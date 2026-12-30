using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;

namespace PolarisDelta.Core.Timeline;

/// <summary>
/// Cúspides y ángulos de un lugar muestreados cada <see cref="SamplingSteps.Houses"/> días, con
/// interpolación de Lagrange cúbica por ángulo. Signos enteros e Iguales se derivan del Ascendente
/// interpolado (sus cúspides son discontinuas o dependen solo del ASC).
/// </summary>
internal sealed class HouseSeries
{
    // ASC, MC, ARMC, Vértex, 12 cúspides
    private const int Stride = 16;

    private readonly double[] _data;
    private readonly bool[] _valid;

    /// <param name="zodiac">
    /// Tropical, del que las cúspides siderales salen restando la ayanamsa; o J2000, que no es una resta (las casas se
    /// proyectan sobre otra eclíptica) y se muestrea aparte.
    /// </param>
    public HouseSeries(GeoLocation location, HouseSystem system, double spanDays, ZodiacSettings zodiac)
    {
        Zodiac = zodiac;
        Location = location;
        System = system;
        int capacity = (int)Math.Ceiling(spanDays / SamplingSteps.Houses) + 5;
        _data = new double[capacity * Stride];
        _valid = new bool[capacity];
    }

    public GeoLocation Location { get; }

    public HouseSystem System { get; }

    public ZodiacSettings Zodiac { get; }

    public double Start { get; private set; }

    public int Count { get; private set; }

    public void Build(EphemerisService ephemeris, double start, double end)
    {
        double h = SamplingSteps.Houses;
        Start = start - 2 * h;
        Count = Math.Min(_valid.Length, (int)Math.Ceiling((end - start) / h) + 5);
        for (int i = 0; i < Count; i++)
        {
            int o = i * Stride;
            _valid[i] = ephemeris.TryCalculateHouses(Start + i * h, Location, System, Zodiac, out HouseCusps c);
            if (!_valid[i]) continue;
            _data[o] = c.Ascendant;
            _data[o + 1] = c.Midheaven;
            _data[o + 2] = c.Armc;
            _data[o + 3] = c.Vertex;
            for (int j = 0; j < 12; j++)
                _data[o + 4 + j] = c[j + 1];
        }
    }

    /// <summary>
    /// Casas interpoladas restando <paramref name="ayanamsa"/> (0 en tropical y si la serie ya es sideral). Devuelve false si alguna muestra
    /// vecina no es válida (círculo polar en sistemas de cuadrante).
    /// </summary>
    public bool TryEvaluate(double jd, double ayanamsa, out HouseCusps houses)
    {
        double h = SamplingSteps.Houses;
        double u = (jd - Start) / h;
        int k = Math.Clamp((int)Math.Floor(u), 1, Count - 3);
        double s = u - k;
        if (!_valid[k - 1] || !_valid[k] || !_valid[k + 1] || !_valid[k + 2])
        {
            houses = default;
            return false;
        }

        double asc = Angle(k, 0, s) - ayanamsa;
        double mc = Angle(k, 1, s) - ayanamsa;
        double armc = Angle(k, 2, s);
        double vertex = Angle(k, 3, s) - ayanamsa;

        CuspBuffer cusps = default;
        switch (System)
        {
            case HouseSystem.WholeSign:
            {
                double first = Math.Floor(AngleMath.Normalize360(asc) / 30.0) * 30.0;
                for (int j = 0; j < 12; j++)
                    cusps[j] = AngleMath.Normalize360(first + 30.0 * j);
                break;
            }
            case HouseSystem.Equal:
                for (int j = 0; j < 12; j++)
                    cusps[j] = AngleMath.Normalize360(asc + 30.0 * j);
                break;
            default:
                for (int j = 0; j < 12; j++)
                    cusps[j] = AngleMath.Normalize360(Angle(k, 4 + j, s) - ayanamsa);
                break;
        }

        houses = new HouseCusps(System, cusps, AngleMath.Normalize360(asc), AngleMath.Normalize360(mc),
            AngleMath.Normalize360(armc), AngleMath.Normalize360(vertex));
        return true;
    }

    private double Angle(int k, int field, double s)
    {
        double y0 = _data[k * Stride + field];
        double ym1 = y0 + AngleMath.Normalize180(_data[(k - 1) * Stride + field] - y0);
        double y1 = y0 + AngleMath.Normalize180(_data[(k + 1) * Stride + field] - y0);
        double y2 = y1 + AngleMath.Normalize180(_data[(k + 2) * Stride + field] - y1);
        return Interpolation.Lagrange4(ym1, y0, y1, y2, s, SamplingSteps.Houses, out _);
    }
}
