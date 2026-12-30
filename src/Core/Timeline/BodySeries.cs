using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;

namespace PolarisDelta.Core.Timeline;

/// <summary>
/// Muestras tropicales equiespaciadas de un cuerpo (valor y velocidad de longitud, latitud, distancia,
/// declinación y ascensión recta) e interpolación de Hermite cúbica entre ellas. Los buffers se dimensionan una vez.
/// </summary>
/// <remarks>
/// Junto al Sol el muestreo se afina: Swiss Ephemeris aplica la desviación gravitatoria de la luz, que cambia hasta 3,5" en
/// las pocas horas en que el planeta pasa por detrás del disco solar (y unas décimas de segundo de arco a 1° de él). Con el
/// paso normal de un planeta lento (2 días) la curva interpolada se apartaba hasta ~4" durante esas conjunciones. Los
/// intervalos cuyos extremos quedan a menos de <see cref="NearSunDegrees"/> (más lo que el planeta puede acercarse dentro
/// del intervalo) se vuelven a muestrear con paso <see cref="FineStep"/>.
/// </remarks>
internal sealed class BodySeries
{
    // lon, dLon, lat, dLat, dist, dDist, dec, dDec, ra, dRa
    private const int Stride = 10;

    // Semipaso de la derivada numérica topocéntrica (~86 s): con pasos menores domina el ruido de redondeo de
    // las posiciones; con mayores, el error de truncamiento (h²/6 · f³, unos 0,15"/día en la Luna).
    private const double DerivativeStep = 1e-3;

    /// <summary>Distancia al Sol (grados) dentro de la cual la desviación de la luz varía demasiado deprisa para el paso normal.</summary>
    private const double NearSunDegrees = 2.0;

    /// <summary>Cota del acercamiento aparente al Sol por día (grados): ~1°/día los planetas lentos, ~2,3°/día Mercurio retrógrado.</summary>
    private double MaxApproachPerDay => Body == CelestialBody.Mercury ? 2.5 : 1.2;

    /// <summary>Paso (días) del muestreo junto al Sol: 45 minutos.</summary>
    private const double FineStep = 1.0 / 32.0;

    /// <summary>Días que como mucho se afinan por ventana (Venus tarda semanas en cruzar la zona en su conjunción superior).</summary>
    private const double MaxFineDays = 48.0;

    private readonly double[] _data;

    // Muestreo fino: _fineSlot[k] es el hueco del intervalo k en _fine (−1 = paso normal). Cada hueco lleva
    // _subdivisions + 1 muestras (extremos incluidos).
    private readonly double[] _fine;
    private readonly int[] _fineSlot;
    private readonly bool[] _nearSun;
    private readonly int _subdivisions;
    private readonly int _fineSlots;
    private readonly double[] _ecliptic = new double[6];
    private readonly double[] _equatorial = new double[6];
    private readonly double[] _eclipticBefore = new double[6];
    private readonly double[] _equatorialBefore = new double[6];
    private readonly double[] _eclipticAfter = new double[6];
    private readonly double[] _equatorialAfter = new double[6];

    public BodySeries(CelestialBody body, double step, double spanDays)
    {
        Body = body;
        Step = step;
        Capacity = (int)Math.Ceiling(spanDays / step) + 3;
        _data = new double[Capacity * Stride];
        _fineSlot = new int[Capacity];
        _nearSun = new bool[Capacity];
        _subdivisions = IsDeflected(body) && step > FineStep ? (int)Math.Ceiling(step / FineStep - 1e-9) : 0;
        _fineSlots = _subdivisions == 0 ? 0 : Math.Min(Capacity, (int)Math.Ceiling(MaxFineDays / step));
        _fine = new double[_fineSlots * (_subdivisions + 1) * Stride];
    }

    /// <summary>Cuerpos a los que Swiss Ephemeris aplica la desviación de la luz junto al Sol y que pasan por detrás de él.</summary>
    private static bool IsDeflected(CelestialBody body) => body is CelestialBody.Mercury or CelestialBody.Venus
        or CelestialBody.Mars or CelestialBody.Jupiter or CelestialBody.Saturn or CelestialBody.Uranus
        or CelestialBody.Neptune or CelestialBody.Pluto or CelestialBody.Eris;

    public CelestialBody Body { get; }

    public double Step { get; }

    public int Capacity { get; }

    public double Start { get; private set; }

    public int Count { get; private set; }

    public bool Available { get; private set; }

    public string? Error { get; private set; }

    /// <summary>
    /// Muestrea [<paramref name="start"/>, <paramref name="end"/>] (con un paso de margen a cada lado).
    /// En topocéntrico las derivadas se obtienen por diferencias centrales: la velocidad topocéntrica que
    /// devuelve Swiss Ephemeris difiere hasta ~20"/día (Luna) de la derivada real de sus posiciones.
    /// </summary>
    public void Build(EphemerisService ephemeris, double start, double end, GeoLocation? topocentric)
    {
        Start = start - Step;
        Count = Math.Min(Capacity, (int)Math.Ceiling((end - start) / Step) + 3);
        Available = false;
        Error = null;
        for (int i = 0; i < Count; i++)
        {
            double jd = Start + i * Step;
            if (!TrySample(ephemeris, jd, topocentric, out string? error))
            {
                Error = error;
                Count = 0;
                return;
            }

            Store(_data, i * Stride);
            _fineSlot[i] = -1;
            _nearSun[i] = _subdivisions > 0 && IsNearSun(ephemeris, jd);
        }

        int used = 0;
        for (int i = 0; i < Count - 1 && used < _fineSlots; i++)
        {
            if (!_nearSun[i] && !_nearSun[i + 1]) continue;
            int first = used * (_subdivisions + 1) * Stride;
            for (int j = 0; j <= _subdivisions; j++)
            {
                if (!TrySample(ephemeris, Start + i * Step + j * Step / _subdivisions, topocentric, out string? error))
                {
                    Error = error;
                    Count = 0;
                    return;
                }

                Store(_fine, first + j * Stride);
            }

            _fineSlot[i] = used++;
        }

        Available = true;
    }

    /// <summary>Deja en <c>_ecliptic</c> y <c>_equatorial</c> la muestra del instante, con las derivadas que se interpolan.</summary>
    private bool TrySample(EphemerisService ephemeris, double jd, GeoLocation? topocentric, out string? error) =>
        ephemeris.TryCalculateTropicalSample(jd, Body, topocentric, _ecliptic, _equatorial, out error)
        && (!topocentric.HasValue || TryNumericDerivatives(ephemeris, jd, topocentric, out error));

    private void Store(double[] target, int o)
    {
        target[o] = _ecliptic[0];
        target[o + 1] = _ecliptic[3];
        target[o + 2] = _ecliptic[1];
        target[o + 3] = _ecliptic[4];
        target[o + 4] = _ecliptic[2];
        target[o + 5] = _ecliptic[5];
        target[o + 6] = _equatorial[1];
        target[o + 7] = _equatorial[4];
        target[o + 8] = _equatorial[0];
        target[o + 9] = _equatorial[3];
    }

    /// <summary>
    /// La muestra recién calculada (<c>_ecliptic</c>) está tan cerca del Sol que el intervalo hay que afinarlo. Solo pide el
    /// Sol a la efeméride si su longitud media ya queda cerca (la ecuación del centro no pasa de 2°).
    /// </summary>
    private bool IsNearSun(EphemerisService ephemeris, double jd)
    {
        double limit = NearSunDegrees + MaxApproachPerDay * Step;
        double meanSun = 280.4665 + 0.98564736 * (jd - 2451545.0);
        if (Math.Abs(AngleMath.Normalize180(_ecliptic[0] - meanSun)) > limit + 3.0) return false;
        if (!ephemeris.TryCalculateLongitude(jd, CelestialBody.Sun, ZodiacSettings.Tropical, out double sun, out _, out _))
            return false;
        double dLon = AngleMath.Normalize180(_ecliptic[0] - sun);
        // La latitud del Sol no llega a 1": la separación es la hipotenusa plana, de sobra a estas distancias.
        return dLon * dLon + _ecliptic[1] * _ecliptic[1] < limit * limit;
    }

    private bool TryNumericDerivatives(EphemerisService ephemeris, double jd, GeoLocation? topocentric,
        out string? error)
    {
        if (!ephemeris.TryCalculateTropicalSample(jd - DerivativeStep, Body, topocentric, _eclipticBefore,
                _equatorialBefore, out error)
            || !ephemeris.TryCalculateTropicalSample(jd + DerivativeStep, Body, topocentric, _eclipticAfter,
                _equatorialAfter, out error))
            return false;

        const double twoH = 2 * DerivativeStep;
        _ecliptic[3] = AngleMath.Normalize180(_eclipticAfter[0] - _eclipticBefore[0]) / twoH;
        _ecliptic[4] = (_eclipticAfter[1] - _eclipticBefore[1]) / twoH;
        _ecliptic[5] = (_eclipticAfter[2] - _eclipticBefore[2]) / twoH;
        _equatorial[4] = (_equatorialAfter[1] - _equatorialBefore[1]) / twoH;
        _equatorial[3] = AngleMath.Normalize180(_equatorialAfter[0] - _equatorialBefore[0]) / twoH;
        return true;
    }

    public bool Covers(double jd) => Available && jd >= Start && jd <= Start + (Count - 1) * Step;

    /// <summary>Muestras, posición de la primera, fracción y paso del intervalo (normal o fino) que contiene el instante.</summary>
    private double[] Locate(double jd, out int a, out double s, out double h)
    {
        double u = (jd - Start) / Step;
        int k = (int)Math.Floor(u);
        if (k >= Count - 1) k = Count - 2;
        if (k < 0) k = 0;
        s = u - k;
        h = Step;
        a = k * Stride;
        int slot = _fineSlot[k];
        if (slot < 0) return _data;

        double v = s * _subdivisions;
        int j = (int)Math.Floor(v);
        if (j >= _subdivisions) j = _subdivisions - 1;
        if (j < 0) j = 0;
        s = v - j;
        h = Step / _subdivisions;
        a = (slot * (_subdivisions + 1) + j) * Stride;
        return _fine;
    }

    /// <summary>Posición tropical interpolada. Requiere <see cref="Covers"/>.</summary>
    public BodyPosition Evaluate(double jd)
    {
        double[] data = Locate(jd, out int a, out double s, out double h);
        int b = a + Stride;

        // Longitud: se desenrolla la muestra siguiente respecto a la anterior para cruzar 360° → 0°.
        double lon0 = data[a];
        double lon1 = lon0 + AngleMath.Normalize180(data[b] - lon0);
        double lon = Interpolation.Hermite(lon0, data[a + 1], lon1, data[b + 1], s, h, out double lonSpeed);
        double lat = Interpolation.Hermite(data[a + 2], data[a + 3], data[b + 2], data[b + 3], s, h, out _);
        double dist = Interpolation.Hermite(data[a + 4], data[a + 5], data[b + 4], data[b + 5], s, h, out _);
        double dec = Interpolation.Hermite(data[a + 6], data[a + 7], data[b + 6], data[b + 7], s, h, out _);

        return new BodyPosition(Body, AngleMath.Normalize360(lon), lat, dist, lonSpeed, dec);
    }

    /// <summary>Ascensión recta tropical (de la fecha) interpolada, 0–360°. Requiere <see cref="Covers"/>.</summary>
    public double EvaluateRightAscension(double jd)
    {
        double[] data = Locate(jd, out int a, out double s, out double h);
        int b = a + Stride;
        double ra0 = data[a + 8];
        double ra1 = ra0 + AngleMath.Normalize180(data[b + 8] - ra0);
        return AngleMath.Normalize360(Interpolation.Hermite(ra0, data[a + 9], ra1, data[b + 9], s, h, out _));
    }
}
