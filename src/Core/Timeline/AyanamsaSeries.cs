using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;

namespace PolarisDelta.Core.Timeline;

/// <summary>
/// Ayanamsa muestreada a paso diario con interpolación de Lagrange cúbica. Swiss Ephemeris define la longitud
/// sideral como tropical − <c>swe_get_ayanamsa_ex_ut</c> (comprobado: diferencia &lt; 1e-9"), así que la
/// conmutación Tropical/Sideral no requiere recalcular posiciones.
/// </summary>
internal sealed class AyanamsaSeries
{
    private readonly double[] _values;

    public AyanamsaSeries(Ayanamsa ayanamsa, double spanDays)
    {
        Ayanamsa = ayanamsa;
        _values = new double[(int)Math.Ceiling(spanDays / SamplingSteps.Ayanamsa) + 5];
    }

    public Ayanamsa Ayanamsa { get; }

    public double Start { get; private set; }

    public int Count { get; private set; }

    public void Build(EphemerisService ephemeris, double start, double end)
    {
        double h = SamplingSteps.Ayanamsa;
        Start = start - 2 * h;
        Count = Math.Min(_values.Length, (int)Math.Ceiling((end - start) / h) + 5);
        for (int i = 0; i < Count; i++)
            _values[i] = ephemeris.GetAyanamsa(Start + i * h, Ayanamsa);
    }

    /// <summary>Ayanamsa (grados) y su variación (grados/día).</summary>
    public double Evaluate(double jd, out double rate)
    {
        double h = SamplingSteps.Ayanamsa;
        double u = (jd - Start) / h;
        int k = (int)Math.Floor(u);
        k = Math.Clamp(k, 1, Count - 3);
        double s = u - k;
        return Interpolation.Lagrange4(_values[k - 1], _values[k], _values[k + 1], _values[k + 2], s, h, out rate);
    }
}
