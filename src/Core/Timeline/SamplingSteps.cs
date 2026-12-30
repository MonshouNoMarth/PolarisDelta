using PolarisDelta.Core.Astro;

namespace PolarisDelta.Core.Timeline;

/// <summary>
/// Paso de muestreo (días) por cuerpo para que la interpolación de Hermite quede por debajo de ~0,1" frente a
/// Swiss Ephemeris (medido en <c>TimelineAccuracyTests</c>). Las posiciones topocéntricas llevan el término
/// diurno de paralaje (periodo de un día; ~1° en la Luna) y requieren pasos mucho más cortos. Junto al Sol, donde la
/// desviación de la luz cambia en horas, <see cref="BodySeries"/> afina el paso por su cuenta.
/// </summary>
public static class SamplingSteps
{
    /// <summary>
    /// Paso de las cúspides: 2,5 minutos (el ARMC avanza ~0,63° por muestra). Con 10 minutos el error llegaba a
    /// 0,75" a 40° de latitud y 17" a 60°; con 2,5 minutos queda en ~0,07" a 60°.
    /// </summary>
    public const double Houses = 1.0 / 576.0;

    /// <summary>Paso de la ayanamsa (función suave: precesión + nutación).</summary>
    public const double Ayanamsa = 1.0;

    /// <summary>Paso del tiempo sidéreo de Greenwich (desenrollado: casi lineal más la nutación).</summary>
    public const double SiderealTime = 1.0;

    public static double For(CelestialBody body, bool topocentric)
    {
        if (topocentric)
        {
            return body switch
            {
                CelestialBody.Moon => 1.0 / 72.0,
                // Mercurio, Venus y Marte pueden acercarse a la Tierra: paralaje diurno de hasta ~30".
                CelestialBody.Mercury or CelestialBody.Venus or CelestialBody.Mars => 1.0 / 12.0,
                CelestialBody.TrueLilith => 1.0 / 24.0,
                _ => 1.0 / 6.0,
            };
        }

        return body switch
        {
            CelestialBody.Moon => 0.25,
            CelestialBody.TrueNode => 0.25,
            // Apogeo osculador: oscila decenas de grados en dos semanas.
            CelestialBody.TrueLilith => 1.0 / 24.0,
            CelestialBody.Mercury => 0.5,
            CelestialBody.Sun or CelestialBody.Venus or CelestialBody.Mars => 1.0,
            _ => 2.0,
        };
    }
}
