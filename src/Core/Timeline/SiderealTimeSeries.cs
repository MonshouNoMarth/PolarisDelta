using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;

namespace PolarisDelta.Core.Timeline;

/// <summary>
/// Tiempo sidéreo aparente de Greenwich muestreado a paso diario y desenrollado (avanza ~360,9856° por día), con
/// interpolación de Lagrange cúbica: la parte lineal y la cuadrática son exactas y la ecuación de los equinoccios
/// (nutación, periodo mínimo relevante de 13,7 días y ~0,2") queda muy por debajo de 0,01".
/// </summary>
internal sealed class SiderealTimeSeries
{
    /// <summary>Avance medio del tiempo sidéreo por día solar medio (grados).</summary>
    private const double DegreesPerDay = 360.98564736629;

    private readonly double[] _values;

    public SiderealTimeSeries(double spanDays)
    {
        _values = new double[(int)Math.Ceiling(spanDays / SamplingSteps.SiderealTime) + 5];
    }

    public double Start { get; private set; }

    public int Count { get; private set; }

    public void Build(EphemerisService ephemeris, double start, double end)
    {
        double h = SamplingSteps.SiderealTime;
        Start = start - 2 * h;
        Count = Math.Min(_values.Length, (int)Math.Ceiling((end - start) / h) + 5);
        for (int i = 0; i < Count; i++)
        {
            double value = ephemeris.SiderealTime(Start + i * h);
            if (i > 0)
            {
                // Desenrollar respecto a la predicción lineal desde la muestra anterior.
                double expected = _values[i - 1] + DegreesPerDay * h;
                value = expected + AngleMath.Normalize180(value - expected);
            }

            _values[i] = value;
        }
    }

    /// <summary>Tiempo sidéreo aparente de Greenwich (grados, 0–360).</summary>
    public double Evaluate(double jd)
    {
        double h = SamplingSteps.SiderealTime;
        double u = (jd - Start) / h;
        int k = (int)Math.Floor(u);
        k = Math.Clamp(k, 1, Count - 3);
        double s = u - k;
        double value = Interpolation.Lagrange4(_values[k - 1], _values[k], _values[k + 1], _values[k + 2], s, h,
            out _);
        return AngleMath.Normalize360(value);
    }
}
