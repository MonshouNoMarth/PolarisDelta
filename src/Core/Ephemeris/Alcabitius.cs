using System;
using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Ephemeris;

/// <summary>
/// Cúspides intermedias de Alcabitius cuando el semiarco diurno del Ascendente degenera: el semiarco (y el nocturno) se
/// divide en tres partes iguales sobre el ecuador y cada punto se lleva a la eclíptica por su círculo horario. Sin asignaciones.
/// </summary>
/// <remarks>
/// cos SA = −tan φ · tan δ, con δ la declinación del Ascendente. En el polo (φ = ±90°, que la biblioteca aparta 10⁻¹⁰ grados)
/// tan φ ~ 10¹¹ y δ ~ 10⁻¹⁰ grados: el producto solo se conoce con cuatro cifras y puede salirse de [−1, 1]. Swiss Ephemeris
/// 2.10 lo acota entonces a ±1 (semiarco de 0° o 180°); SwissEphNet 2.8 no, y deja las cúspides en NaN.
/// </remarks>
internal static class Alcabitius
{
    private const double DegToRad = Math.PI / 180.0;

    /// <summary>
    /// Semiarco diurno (0° o 180°) al que Swiss Ephemeris C acota el caso degenerado: el del signo de −tan φ · tan δ.
    /// </summary>
    /// <param name="ascendant">Ascendente tropical (grados), el que acompaña a las cúspides.</param>
    public static double DegenerateSemiArc(double latitude, double ascendant)
    {
        // δ tiene el signo de sen(Ascendente): la oblicuidad está entre 0° y 90°.
        bool positive = (latitude < 0) == (Math.Sin(ascendant * DegToRad) > 0);
        return positive ? 0.0 : 180.0;
    }

    /// <summary>Longitud tropical (grados) de la cúspide XI, XII, II o III para ese semiarco diurno.</summary>
    public static double Cusp(int house, double armc, double obliquity, double semiArc)
    {
        double nocturnal = 180.0 - semiArc;
        double rightAscension = house switch
        {
            11 => armc + semiArc / 3.0,
            12 => armc + 2.0 * semiArc / 3.0,
            2 => armc + 180.0 - 2.0 * nocturnal / 3.0,
            3 => armc + 180.0 - nocturnal / 3.0,
            _ => throw new ArgumentOutOfRangeException(nameof(house), house, "Solo XI, XII, II y III."),
        };
        return Placidus.EclipticLongitude(rightAscension, obliquity);
    }
}
