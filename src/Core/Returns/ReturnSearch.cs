using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;

namespace PolarisDelta.Core.Returns;

/// <summary>
/// Instante en que el Sol o la Luna vuelven a una longitud eclíptica dada (revolución solar o lunar): raíz de
/// <c>longitud(t) − objetivo</c> por Newton sobre Swiss Ephemeris, con la velocidad real como derivada.
/// </summary>
/// <remarks>
/// Solo Sol y Luna: su longitud geocéntrica crece siempre, así que hay un único cruce por vuelta. Los retornos de los
/// planetas, que retrogradan y pueden cruzar tres veces, se buscan con <see cref="Cycles.CycleSearch"/>.
/// Acción puntual (unas cinco llamadas a Swiss Ephemeris): no usar en bucles por frame.
/// </remarks>
public sealed class ReturnSearch
{
    /// <summary>Precisión del instante en días (~0,09 ms): el Sol recorre 4·10⁻⁶" en ese tiempo y la Luna 5·10⁻⁵".</summary>
    private const double TimeTolerance = 1e-9;

    private const int MaxIterations = 30;

    private readonly EphemerisService _ephemeris;

    public ReturnSearch(EphemerisService ephemeris)
    {
        _ephemeris = ephemeris ?? throw new ArgumentNullException(nameof(ephemeris));
    }

    /// <summary>
    /// Día juliano (UT) del cruce de <paramref name="body"/> por <paramref name="targetLongitude"/> más cercano a
    /// <paramref name="nearJulianDayUt"/>, con posiciones geocéntricas aparentes en <paramref name="zodiac"/>.
    /// </summary>
    /// <param name="residualArcsec">Distancia a la longitud pedida en el instante devuelto, en segundos de arco.</param>
    /// <exception cref="ArgumentException">El cuerpo no es el Sol ni la Luna, o un argumento no es finito.</exception>
    /// <exception cref="EphemerisException">El cruce cae fuera de las efemérides instaladas, o no converge.</exception>
    public double Find(CelestialBody body, double targetLongitude, in ZodiacSettings zodiac, double nearJulianDayUt,
        out double residualArcsec)
    {
        if (body is not (CelestialBody.Sun or CelestialBody.Moon))
            throw new ArgumentException("Solo se buscan revoluciones del Sol y de la Luna.", nameof(body));
        if (!double.IsFinite(targetLongitude))
            throw new ArgumentException("La longitud debe ser un número finito.", nameof(targetLongitude));
        if (!double.IsFinite(nearJulianDayUt))
            throw new ArgumentException("El instante debe ser un número finito.", nameof(nearJulianDayUt));

        double t = nearJulianDayUt;
        for (int i = 0; i < MaxIterations; i++)
        {
            double offset = Offset(body, targetLongitude, zodiac, t, out double speed);
            if (speed <= 0)
                throw new EphemerisException($"Velocidad no positiva de {body} en JD {t}: no se puede buscar su revolución.");

            double step = -offset / speed;
            t += step;
            if (Math.Abs(step) < TimeTolerance)
            {
                residualArcsec = Math.Abs(Offset(body, targetLongitude, zodiac, t, out _)) * 3600.0;
                return t;
            }
        }

        throw new EphemerisException($"La búsqueda de la revolución de {body} no converge cerca de JD {nearJulianDayUt}.");
    }

    /// <summary>Distancia con signo (−180°, 180°] del cuerpo a la longitud buscada.</summary>
    private double Offset(CelestialBody body, double target, in ZodiacSettings zodiac, double jd, out double speed)
    {
        if (!_ephemeris.TryCalculateLongitude(jd, body, zodiac, out double longitude, out speed, out string? error))
            throw new EphemerisException(error!);
        return AngleMath.Normalize180(longitude - target);
    }
}
