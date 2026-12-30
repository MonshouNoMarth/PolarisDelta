using System;
using System.IO;
using System.Threading;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Eclipses;
using SwissEphNet;

namespace PolarisDelta.Core.Ephemeris;

/// <summary>
/// Único punto de contacto con Swiss Ephemeris. Crear una sola instancia por proceso, al arrancar, y
/// liberarla al salir (<see cref="Dispose"/> llama a <c>swe_close</c>).
/// </summary>
/// <remarks>
/// <para>Swiss Ephemeris guarda estado global (modo sideral, observador topocéntrico, ficheros abiertos).
/// Todas las llamadas se serializan con un lock y cada cálculo fija explícitamente el estado que necesita
/// (<c>swe_set_sid_mode</c>, <c>swe_set_topo</c>) antes de usarlo, de modo que ninguna llamada hereda
/// configuración de la anterior.</para>
/// <para>Los métodos de cálculo no asignan memoria en el camino de éxito: usan buffers preasignados.</para>
/// </remarks>
public sealed class EphemerisService : IDisposable
{
    private const int SweOk = 0;

    private readonly Lock _gate = new();
    private readonly SwissEph _swe;
    private readonly string _ephePath;

    // Buffers reutilizados (protegidos por _gate).
    private readonly double[] _xx = new double[6];
    private readonly double[] _xxEquatorial = new double[6];
    private readonly double[] _cusps = new double[13];
    private readonly double[] _ascmc = new double[10];
    private readonly double[] _jd = new double[2];
    private readonly double[] _geopos = new double[10];
    private readonly double[] _eclipseAttr = new double[20];
    private readonly double[] _cachedStar = new double[6];

    private StarCache _starCache;

    private bool _disposed;

    // Fichero de efemérides (bloque de 600 años: sepl_12 = 1200–1799, sepl_18 = 1800–2399) de la última llamada.
    private int _fileBlock = int.MinValue;

    // Estado global de Swiss Ephemeris fijado por la última llamada, para restaurarlo tras Reopen.
    private int _siderealMode = -1;
    private GeoLocation? _topocentric;

    /// <summary>
    /// Aceleración de marea de la Luna de DE441 (″/siglo², <c>SE_TIDAL_DE441</c>), la de los ficheros .se1 de Swiss
    /// Ephemeris 2.10 instalados: Swiss Ephemeris C la toma de la cabecera del fichero para ΔT. SwissEphNet 2.8 no
    /// conoce DE441 y deja −25,58; con ese valor ΔT difiere de C en 18 s en 1200 (10" en la Luna) y ~1 s en 1800.
    /// </summary>
    private const double TidalAcceleration = -25.936;

    /// <summary>Día juliano del 1800-01-01 (gregoriano), comienzo de sepl_18.</summary>
    private const double Block18Start = 2378496.5;

    /// <param name="ephemerisDirectory">Carpeta con <c>sepl_*.se1</c>, <c>semo_*.se1</c>, etc.</param>
    /// <exception cref="DirectoryNotFoundException">La carpeta no existe.</exception>
    /// <exception cref="EphemerisException">No hay ficheros de planetas o Luna.</exception>
    public EphemerisService(string ephemerisDirectory)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(ephemerisDirectory);
        string full = Path.GetFullPath(ephemerisDirectory);
        if (!Directory.Exists(full))
            throw new DirectoryNotFoundException($"No existe la carpeta de efemérides: {full}");
        if (Directory.GetFiles(full, "sepl_*.se1").Length == 0 || Directory.GetFiles(full, "semo_*.se1").Length == 0)
            throw new EphemerisException($"Faltan ficheros sepl_*.se1 / semo_*.se1 en {full}");

        _ephePath = full.TrimEnd('/', '\\');
        _swe = new SwissEph();
        // SwissEphNet (netstandard) no abre ficheros por sí mismo: sin este manejador cae en silencio a
        // Moshier (precisión ~1" peor y sin asteroides).
        _swe.OnLoadFile += OnLoadFile;
        _swe.swe_set_ephe_path(_ephePath);
        _swe.swe_set_tid_acc(TidalAcceleration);
    }

    /// <summary>
    /// SwissEphNet 2.8 no libera los búferes de un cuerpo al pasar de un fichero .se1 a otro: si el nuevo tiene más
    /// coeficientes (Júpiter y Saturno de sepl_18 a sepl_12) lanza <see cref="IndexOutOfRangeException"/>, y una vez
    /// leídos los dos devuelve posiciones corruptas sin avisar (medido: 36" en la Luna, grados en Júpiter). Al cambiar
    /// de bloque de 600 años se cierra y se reabre la efeméride (y se restauran el modo sideral y el observador).
    /// Cerca del cambio de fichero una sola llamada puede leer los dos (tiempo de luz y ΔT): ver <see cref="Calc"/>.
    /// Llamar dentro de <c>_gate</c>.
    /// </summary>
    private void PrepareFor(double jdUt)
    {
        int block = (int)Math.Floor((jdUt - Block18Start) / (600 * 365.2425));
        if (block == _fileBlock) return;
        if (_fileBlock != int.MinValue) Reopen();
        _fileBlock = block;
    }

    private void Reopen()
    {
        _swe.swe_close();
        _swe.swe_set_ephe_path(_ephePath);
        _swe.swe_set_tid_acc(TidalAcceleration);
        if (_siderealMode >= 0) SetSiderealMode(_siderealMode);
        if (_topocentric is GeoLocation t) _swe.swe_set_topo(t.Longitude, t.Latitude, t.AltitudeMeters);
    }

    private void SetSiderealMode(int mode)
    {
        _siderealMode = mode;
        var ayanamsa = (Ayanamsa)mode;
        if (TryGetDefinition(ayanamsa, out double t0, out double value))
            _swe.swe_set_sid_mode(SwissEph.SE_SIDM_USER, t0, value);
        else
            _swe.swe_set_sid_mode(mode, 0, 0);
        if (SweCodes.IsStarBased(ayanamsa)) PrepareAyanamsaStar(ayanamsa);
    }

    /// <summary>
    /// Ayanamsas cuya definición cambió en Swiss Ephemeris después de la versión 2.08 que porta SwissEphNet: instante
    /// inicial (JD TT) y valor medio en él (grados) de Swiss Ephemeris 2.10.03 (<c>sweph.h</c>, tabla <c>ayanamsa[]</c>).
    /// En De Luce y Aldebarán 15 Tauro cambiaron las constantes (22" y 1,8"); en las otras cuatro, 2.10 corrige la
    /// diferencia entre el modelo de precesión original de cada una y el actual (0,14" a 0,83"): el valor es el que da
    /// <c>swe_get_ayanamsa_ex</c> con <c>SEFLG_NONUT</c> en el instante inicial.
    /// </summary>
    private bool TryGetDefinition(Ayanamsa ayanamsa, out double t0, out double value)
    {
        (t0, value) = ayanamsa switch
        {
            Ayanamsa.FaganBradley => (2433282.42346, 24.041929837076),
            Ayanamsa.Lahiri => (2435553.5, 23.245560954595),
            Ayanamsa.Raman => (2415020.0, 21.014210012518),
            Ayanamsa.Krishnamurti => (2415020.0, 22.363659012518),
            Ayanamsa.DeLuce => (FromUt(1721057.5), 0.0),
            Ayanamsa.Aldebaran15Tau => (FromUt(1684532.5), -4.44138598),
            _ => (double.NaN, 0.0),
        };
        return !double.IsNaN(t0);

        double FromUt(double jdUt) => jdUt + _swe.swe_deltat(jdUt);
    }

    /// <summary>
    /// Las ayanamsas definidas por una estrella la buscan con <c>swe_fixstar</c>, que en SwissEphNet 2.8 tiene dos
    /// defectos: (1) su lector no borra la marca de fin de fichero al rebobinar, así que True Citra («Spica») falla
    /// siempre después de haber cargado el catálogo con cualquier estrella fija; (2) comparte con <c>swe_fixstar2</c> el
    /// nombre de la última estrella pero no sus datos, así que tras pedir Spica como estrella fija devolvía en silencio la
    /// ayanamsa de otra estrella (176° de error medidos tras True Revati). Se evitan pidiendo antes una estrella
    /// incorporada en la biblioteca («mula»), que pone de acuerdo nombre y datos, y después «spica» en minúsculas, que también
    /// está incorporada y queda en la caché. Llamar dentro de <c>_gate</c> después de <see cref="PrepareFor"/>.
    /// </summary>
    private void PrepareAyanamsaStar(Ayanamsa ayanamsa)
    {
        if (ayanamsa == Ayanamsa.TrueCitra && _starCache == StarCache.Spica) return;
        if (_starCache == StarCache.FixedStar) CacheBuiltInStar("mula");
        _starCache = StarCache.AyanamsaStar;
        if (ayanamsa != Ayanamsa.TrueCitra) return;
        CacheBuiltInStar("spica");
        _starCache = StarCache.Spica;
    }

    private void CacheBuiltInStar(string name)
    {
        string serr = string.Empty;
        // El instante no importa, pero debe ser del fichero .se1 abierto (ver PrepareFor).
        _swe.swe_fixstar_ut(ref name, _fileBlock < 0 ? Block18Start - 100000 : Block18Start + 100000,
            SwissEph.SEFLG_SWIEPH, _cachedStar, ref serr);
    }

    /// <summary>De qué función es la última estrella que recuerda SwissEphNet (ver <see cref="PrepareAyanamsaStar"/>).</summary>
    private enum StarCache
    {
        /// <summary>De <c>swe_fixstar2</c> (o ninguna).</summary>
        FixedStar,

        /// <summary>De <c>swe_fixstar</c>: la de una ayanamsa cualquiera.</summary>
        AyanamsaStar,

        /// <summary>De <c>swe_fixstar</c> y es Spica.</summary>
        Spica,
    }

    private void SetTopocentric(in GeoLocation observer)
    {
        _topocentric = observer;
        _swe.swe_set_topo(observer.Longitude, observer.Latitude, observer.AltitudeMeters);
    }

    /// <summary>
    /// <c>swe_calc_ut</c> a salvo del defecto de SwissEphNet descrito en <see cref="PrepareFor"/> cuando una misma
    /// llamada cruza de fichero (a menos de unas horas de 1800-01-01: tiempo de luz y ΔT). Si falla, se reabre la
    /// efeméride y se calcula antes el cuerpo un día a un lado y otro del instante, para que su búfer quede
    /// dimensionado por el fichero con más coeficientes, y se repite; después se vuelve a reabrir.
    /// </summary>
    private int Calc(double jdUt, int ipl, int flags, double[] xx, ref string serr)
    {
        // A menos de un día del cambio de fichero (luz de Plutón ~5,5 h, ΔT ~20 s) se calcula con la efeméride recién
        // abierta y se vuelve a cerrar después, para que ninguna llamada herede ni deje los dos ficheros leídos.
        bool nearSwitch = Math.Abs(jdUt - Block18Start) < 1.0;
        if (nearSwitch) Reopen();
        try
        {
            int result = _swe.swe_calc_ut(jdUt, ipl, flags, xx, ref serr);
            if (nearSwitch) Reopen();
            return result;
        }
        catch (IndexOutOfRangeException)
        {
        }

        foreach (double side in (ReadOnlySpan<double>)[-1.0, 1.0])
        {
            Reopen();
            try
            {
                string ignored = string.Empty;
                _swe.swe_calc_ut(jdUt + side, ipl, flags, xx, ref ignored);
                serr = string.Empty;
                int ret = _swe.swe_calc_ut(jdUt, ipl, flags, xx, ref serr);
                // Con los dos ficheros leídos sin cerrar, las llamadas siguientes de SwissEphNet devuelven valores
                // corruptos (sin excepción): se deja la efeméride limpia antes de devolver este resultado.
                Reopen();
                return ret;
            }
            catch (IndexOutOfRangeException)
            {
            }
        }

        Reopen();
        throw new EphemerisException($"SwissEphNet no pudo calcular el cuerpo {ipl} en JD {jdUt} (cambio de fichero .se1).");
    }

    public string EphemerisDirectory => _ephePath;

    /// <summary>Día juliano para una fecha gregoriana y hora decimal en UT1 (<c>swe_julday</c>).</summary>
    public double JulianDay(int year, int month, int day, double hourUt)
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            return _swe.swe_julday(year, month, day, hourUt, SwissEph.SE_GREG_CAL);
        }
    }

    /// <summary>
    /// Inversa de <see cref="UtcToJulianDayUt"/>: instante UTC de un día juliano UT1 (<c>swe_jdut1_to_utc</c>), con
    /// resolución de 100 ns. Un instante dentro de un segundo intercalar (23:59:60) se lleva al final del 23:59:59. El resultado
    /// vuelve al mismo día juliano con <see cref="UtcToJulianDayUt"/>.
    /// </summary>
    public DateTime JulianDayUtToUtc(double jdUt)
    {
        if (!double.IsFinite(jdUt))
            throw new ArgumentException("El día juliano debe ser un número finito.", nameof(jdUt));

        int year = 0, month = 0, day = 0, hour = 0, minute = 0;
        double seconds = 0;
        lock (_gate)
        {
            ThrowIfDisposed();
            _swe.swe_jdut1_to_utc(jdUt, SwissEph.SE_GREG_CAL, ref year, ref month, ref day, ref hour, ref minute,
                ref seconds);
        }

        if (year is < 1 or > 9999)
            throw new EphemerisException($"JD {jdUt} queda fuera del calendario representable (años 1 a 9999).");
        long ticks = Math.Clamp((long)Math.Round(seconds * TimeSpan.TicksPerSecond), 0, 60 * TimeSpan.TicksPerSecond - 1);
        DateTime utc = new DateTime(year, month, day, hour, minute, 0, DateTimeKind.Utc).AddTicks(ticks);

        // swe_jdut1_to_utc y swe_utc_to_jd no son inversas exactas el día en que la ΔT extrapolada deja de seguir los segundos
        // intercalares (2033-09-16, desde las 16 h: 1 s). Manda swe_utc_to_jd, que es por donde entra todo instante civil.
        double residual = (jdUt - UtcToJulianDayUt(utc)) * 86400;
        if (Math.Abs(residual) > 1e-3 && Math.Abs(residual) < 2)
        {
            DateTime corrected = utc.AddTicks((long)Math.Round(residual * TimeSpan.TicksPerSecond));
            if (corrected.Year is >= 1 and <= 9999 && Math.Abs(jdUt - UtcToJulianDayUt(corrected)) * 86400 < Math.Abs(residual) / 2)
                utc = corrected;
        }

        return utc;
    }

    /// <summary>Convierte un instante UTC a día juliano UT1 (<c>swe_utc_to_jd</c>, con segundos intercalares).</summary>
    public double UtcToJulianDayUt(DateTime utc)
    {
        if (utc.Kind != DateTimeKind.Utc)
            throw new ArgumentException("El instante debe ser DateTimeKind.Utc; convierta antes con CivilTime.ToUtc.",
                nameof(utc));

        double seconds = utc.Second + (utc.Ticks % TimeSpan.TicksPerSecond) / (double)TimeSpan.TicksPerSecond;
        lock (_gate)
        {
            ThrowIfDisposed();
            string serr = string.Empty;
            int ret = _swe.swe_utc_to_jd(utc.Year, utc.Month, utc.Day, utc.Hour, utc.Minute, seconds,
                SwissEph.SE_GREG_CAL, _jd, ref serr);
            if (ret < SweOk)
                throw new EphemerisException($"swe_utc_to_jd: {serr}");
            return _jd[1];
        }
    }

    /// <summary>Calcula la posición de un cuerpo; lanza <see cref="EphemerisException"/> si falla.</summary>
    public BodyPosition Calculate(double jdUt, CelestialBody body, in CalculationOptions options)
    {
        if (!TryCalculate(jdUt, body, options, out BodyPosition position, out string? error))
            throw new EphemerisException(error!);
        return position;
    }

    /// <summary>
    /// Calcula longitud, latitud, distancia y velocidad eclípticas (tropicales o siderales) y la declinación.
    /// Devuelve false con un mensaje si Swiss Ephemeris informa de error o si faltaría el fichero de efemérides.
    /// </summary>
    public bool TryCalculate(double jdUt, CelestialBody body, in CalculationOptions options,
        out BodyPosition position, out string? error)
    {
        int ipl = SweCodes.BodyId(body);
        int baseFlags = SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED;

        lock (_gate)
        {
            ThrowIfDisposed();
            PrepareFor(jdUt);
            if (options.Topocentric is GeoLocation observer)
            {
                SetTopocentric(observer);
                baseFlags |= SwissEph.SEFLG_TOPOCTR;
            }

            int eclipticFlags = baseFlags;
            if (options.Zodiac.IsSidereal)
            {
                SetSiderealMode((int)options.Zodiac.Ayanamsa);
                eclipticFlags |= SwissEph.SEFLG_SIDEREAL;
            }

            string serr = string.Empty;
            int ret = Calc(jdUt, ipl, eclipticFlags, _xx, ref serr);
            if (!CheckResult(body, ret, serr, _xx, out error))
            {
                position = default;
                return false;
            }

            serr = string.Empty;
            ret = Calc(jdUt, ipl, baseFlags | SwissEph.SEFLG_EQUATORIAL, _xxEquatorial, ref serr);
            if (!CheckResult(body, ret, serr, _xxEquatorial, out error))
            {
                position = default;
                return false;
            }

            position = new BodyPosition(body, _xx[0], _xx[1], _xx[2], _xx[3], _xxEquatorial[1]);
            return true;
        }
    }

    /// <summary>
    /// Muestra tropical completa para precálculo: <paramref name="ecliptic"/> recibe lon, lat, dist y sus
    /// velocidades; <paramref name="equatorial"/>, AR, declinación, dist y sus velocidades (6 valores cada uno).
    /// Mismas comprobaciones de error que <see cref="TryCalculate"/>.
    /// </summary>
    internal bool TryCalculateTropicalSample(double jdUt, CelestialBody body, GeoLocation? topocentric,
        Span<double> ecliptic, Span<double> equatorial, out string? error)
    {
        int ipl = SweCodes.BodyId(body);
        int flags = SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED;

        lock (_gate)
        {
            ThrowIfDisposed();
            PrepareFor(jdUt);
            if (topocentric is GeoLocation observer)
            {
                SetTopocentric(observer);
                flags |= SwissEph.SEFLG_TOPOCTR;
            }

            string serr = string.Empty;
            int ret = Calc(jdUt, ipl, flags, _xx, ref serr);
            if (!CheckResult(body, ret, serr, _xx, out error))
                return false;

            serr = string.Empty;
            ret = Calc(jdUt, ipl, flags | SwissEph.SEFLG_EQUATORIAL, _xxEquatorial, ref serr);
            if (!CheckResult(body, ret, serr, _xxEquatorial, out error))
                return false;

            _xx.AsSpan().CopyTo(ecliptic);
            _xxEquatorial.AsSpan().CopyTo(equatorial);
            return true;
        }
    }

    /// <summary>
    /// Solo longitud eclíptica geocéntrica y su velocidad (°/día) en el zodiaco pedido: una única llamada a
    /// <c>swe_calc_ut</c> (sin la ecuatorial), para búsquedas de raíces que evalúan miles de instantes.
    /// Mismas comprobaciones de error que <see cref="TryCalculate"/>.
    /// </summary>
    internal bool TryCalculateLongitude(double jdUt, CelestialBody body, in ZodiacSettings zodiac,
        out double longitude, out double speed, out string? error)
    {
        int ipl = SweCodes.BodyId(body);
        int flags = SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_SPEED;

        lock (_gate)
        {
            ThrowIfDisposed();
            PrepareFor(jdUt);
            if (zodiac.IsSidereal)
            {
                SetSiderealMode((int)zodiac.Ayanamsa);
                flags |= SwissEph.SEFLG_SIDEREAL;
            }

            string serr = string.Empty;
            int ret = Calc(jdUt, ipl, flags, _xx, ref serr);
            if (!CheckResult(body, ret, serr, _xx, out error))
            {
                longitude = 0;
                speed = 0;
                return false;
            }

            longitude = _xx[0];
            speed = _xx[3];
            return true;
        }
    }

    /// <summary>Cúspides y ángulos con <c>swe_houses_ex</c> en el zodiaco pedido.</summary>
    /// <exception cref="EphemerisException">No hay solución (sistemas de cuadrante dentro del círculo polar).</exception>
    public HouseCusps CalculateHouses(double jdUt, in GeoLocation location, HouseSystem system,
        in ZodiacSettings zodiac)
    {
        if (!TryCalculateHouses(jdUt, location, system, zodiac, out HouseCusps houses))
            throw new EphemerisException(
                $"swe_houses_ex ({system}) falló para latitud {location.Latitude:F4}° (posible círculo polar o instante fuera de rango).");
        return houses;
    }

    /// <summary>Como <see cref="CalculateHouses"/>, pero devuelve false en vez de lanzar si no hay solución.</summary>
    internal bool TryCalculateHouses(double jdUt, in GeoLocation location, HouseSystem system,
        in ZodiacSettings zodiac, out HouseCusps houses)
    {
        char hsys = SweCodes.HouseSystemCode(system);
        lock (_gate)
        {
            ThrowIfDisposed();
            int flags = 0;
            if (zodiac.IsSidereal)
            {
                // Las ayanamsas definidas por una estrella leen la posición de la Tierra en los ficheros .se1.
                PrepareFor(jdUt);
                SetSiderealMode((int)zodiac.Ayanamsa);
                flags |= SwissEph.SEFLG_SIDEREAL;
            }

            Array.Clear(_cusps);
            Array.Clear(_ascmc);
            int ret = _swe.swe_houses_ex(jdUt, flags, location.Latitude, location.Longitude, hsys, _cusps, _ascmc);
            if (ret < SweOk || !double.IsFinite(_ascmc[SwissEph.SE_ASC]))
            {
                houses = default;
                return false;
            }

            if (system == HouseSystem.Placidus &&
                !RefinePlacidus(jdUt, location.Latitude, zodiac.IsSidereal && zodiac.Ayanamsa == Ayanamsa.J2000))
            {
                houses = default;
                return false;
            }

            if (system == HouseSystem.Alcabitius && HasMissingCusp() &&
                !RefineAlcabitius(jdUt, location.Latitude, zodiac.IsSidereal && zodiac.Ayanamsa == Ayanamsa.J2000))
            {
                houses = default;
                return false;
            }

            if (system == HouseSystem.WholeSign)
            {
                // Desde el comienzo del signo del Ascendente en el zodiaco pedido. Al proyectar sobre la eclíptica de J2000 la
                // biblioteca redondea antes de restar la ayanamsa y las cúspides no caen en comienzos de signo.
                double first = 30.0 * Math.Floor(AngleMath.Normalize360(_ascmc[SwissEph.SE_ASC]) / 30.0);
                for (int i = 0; i < 12; i++) _cusps[i + 1] = AngleMath.Normalize360(first + 30.0 * i);
            }

            CuspBuffer buffer = default;
            for (int i = 0; i < 12; i++)
                buffer[i] = _cusps[i + 1];

            houses = new HouseCusps(system, buffer, _ascmc[SwissEph.SE_ASC], _ascmc[SwissEph.SE_MC],
                _ascmc[SwissEph.SE_ARMC], _ascmc[SwissEph.SE_VERTEX]);
            return true;
        }
    }

    /// <summary>Oblicuidad verdadera de la eclíptica de la fecha (grados; <c>SE_ECL_NUT</c>).</summary>
    public double TrueObliquity(double jdUt)
    {
        if (!double.IsFinite(jdUt)) throw new ArgumentException("Día juliano no válido.", nameof(jdUt));
        lock (_gate)
        {
            ThrowIfDisposed();
            // La ΔT de swe_calc_ut puede abrir el fichero de planetas (para leer su aceleración de marea): que sea el del bloque.
            PrepareFor(jdUt);
            string serr = string.Empty;
            if (_swe.swe_calc_ut(jdUt, SwissEph.SE_ECL_NUT, SwissEph.SEFLG_SWIEPH, _xx, ref serr) < SweOk || !double.IsFinite(_xx[0]) || _xx[0] == 0)
                throw new EphemerisException($"No se pudo calcular la oblicuidad en JD {jdUt}: {serr}");
            return _xx[0];
        }
    }

    /// <summary>
    /// Cúspides y ángulos a partir del ARMC (<c>swe_houses_armc</c>), para cartas que no tienen instante propio (ángulos
    /// progresados o dirigidos). El resultado es tropical menos <paramref name="ayanamsa"/> (0 = tropical).
    /// </summary>
    /// <param name="armc">Ascensión recta del medio cielo (grados).</param>
    /// <param name="obliquity">Oblicuidad de la eclíptica (grados).</param>
    /// <exception cref="EphemerisException">No hay solución (sistemas de cuadrante dentro del círculo polar).</exception>
    public HouseCusps CalculateHousesFromArmc(double armc, double latitude, double obliquity, HouseSystem system,
        double ayanamsa = 0)
    {
        if (!double.IsFinite(armc) || !double.IsFinite(obliquity) || !double.IsFinite(ayanamsa) ||
            !(Math.Abs(latitude) <= 90))
            throw new ArgumentException("ARMC, latitud, oblicuidad o ayanamsa no válidos.");
        char hsys = SweCodes.HouseSystemCode(system);
        armc = AngleMath.Normalize360(armc);
        lock (_gate)
        {
            ThrowIfDisposed();
            Array.Clear(_cusps);
            Array.Clear(_ascmc);
            int ret = _swe.swe_houses_armc(armc, latitude, obliquity, hsys, _cusps, _ascmc);
            if (ret < SweOk || !double.IsFinite(_ascmc[SwissEph.SE_ASC]))
                throw new EphemerisException(
                    $"swe_houses_armc ({system}) falló para latitud {latitude:F4}° (posible círculo polar).");

            if (system == HouseSystem.Placidus)
            {
                // Mismo refinado que en TryCalculateHouses: SwissEphNet 2.8 no itera hasta converger.
                ReadOnlySpan<int> refined = [11, 12, 2, 3];
                foreach (int house in refined)
                {
                    double cusp = AngleMath.Normalize360(Placidus.Cusp(house, armc, latitude, obliquity));
                    if (!double.IsFinite(cusp))
                        throw new EphemerisException($"Placidus no tiene solución en la latitud {latitude:F4}°.");
                    _cusps[house] = cusp;
                    _cusps[house > 6 ? house - 6 : house + 6] = AngleMath.Normalize360(cusp + 180.0);
                }
            }

            if (system == HouseSystem.Alcabitius && HasMissingCusp())
            {
                // Mismo arreglo que en TryCalculateHouses: en el polo SwissEphNet 2.8 puede devolver NaN.
                double semiArc = Alcabitius.DegenerateSemiArc(latitude, _ascmc[SwissEph.SE_ASC]);
                ReadOnlySpan<int> refined = [11, 12, 2, 3];
                foreach (int house in refined)
                {
                    double cusp = Alcabitius.Cusp(house, armc, obliquity, semiArc);
                    if (!double.IsFinite(cusp))
                        throw new EphemerisException($"Alcabitius no tiene solución en la latitud {latitude:F4}°.");
                    _cusps[house] = cusp;
                    _cusps[house > 6 ? house - 6 : house + 6] = AngleMath.Normalize360(cusp + 180.0);
                }
            }

            double ascendant = AngleMath.Normalize360(_ascmc[SwissEph.SE_ASC] - ayanamsa);
            CuspBuffer buffer = default;
            double first = 30.0 * Math.Floor(ascendant / 30.0);
            for (int i = 0; i < 12; i++)
                buffer[i] = system == HouseSystem.WholeSign
                    ? AngleMath.Normalize360(first + 30.0 * i)
                    : AngleMath.Normalize360(_cusps[i + 1] - ayanamsa);
            return new HouseCusps(system, buffer, ascendant, AngleMath.Normalize360(_ascmc[SwissEph.SE_MC] - ayanamsa),
                armc, AngleMath.Normalize360(_ascmc[SwissEph.SE_VERTEX] - ayanamsa));
        }
    }

    /// <summary>
    /// Recalcula las cúspides intermedias de Placidus en <c>_cusps</c>. SwissEphNet 2.8 las obtiene con un número fijo de
    /// iteraciones que no basta en latitudes altas (6" a 64°, 500" junto al círculo polar); Swiss Ephemeris 2.10 itera
    /// hasta converger. Llamar dentro de <c>_gate</c>, tras una llamada correcta a <c>swe_houses_ex</c>.
    /// </summary>
    private bool RefinePlacidus(double jdUt, double latitude, bool j2000Ecliptic)
    {
        string serr = string.Empty;
        if (_swe.swe_calc_ut(jdUt, SwissEph.SE_ECL_NUT, 0, _xx, ref serr) < SweOk) return false;
        // [0] oblicuidad verdadera, [1] media. En J2000 las casas van sobre la eclíptica de J2000, y ARMC (que la
        // biblioteca devuelve ya referido a ella) también.
        double obliquity = j2000Ecliptic ? J2000Ecliptic.Obliquity(jdUt) + _xx[0] - _xx[1] : _xx[0];
        double armc = _ascmc[SwissEph.SE_ARMC];
        // Con cúspides siderales, la diferencia entre el MC desde el equinoccio y el devuelto es la ayanamsa.
        double shift = AngleMath.Normalize180(Placidus.EclipticLongitude(armc, obliquity) - _ascmc[SwissEph.SE_MC]);
        ReadOnlySpan<int> houses = [11, 12, 2, 3];
        foreach (int house in houses)
        {
            double cusp = AngleMath.Normalize360(Placidus.Cusp(house, armc, latitude, obliquity) - shift);
            _cusps[house] = cusp;
            _cusps[house > 6 ? house - 6 : house + 6] = AngleMath.Normalize360(cusp + 180.0);
        }

        return true;
    }

    /// <summary>Alguna de las doce cúspides de <c>_cusps</c> no es un número.</summary>
    private bool HasMissingCusp()
    {
        for (int i = 1; i <= 12; i++)
            if (!double.IsFinite(_cusps[i])) return true;
        return false;
    }

    /// <summary>
    /// Da las cúspides intermedias de Alcabitius en <c>_cusps</c> cuando SwissEphNet 2.8 las deja en NaN: en el polo el
    /// coseno del semiarco se sale de [−1, 1] por redondeo y la biblioteca no lo acota, como sí hace Swiss Ephemeris 2.10.
    /// Llamar dentro de <c>_gate</c>, tras una llamada correcta a <c>swe_houses_ex</c>.
    /// </summary>
    private bool RefineAlcabitius(double jdUt, double latitude, bool j2000Ecliptic)
    {
        string serr = string.Empty;
        if (_swe.swe_calc_ut(jdUt, SwissEph.SE_ECL_NUT, 0, _xx, ref serr) < SweOk) return false;
        // Como en RefinePlacidus: oblicuidad de la eclíptica de las casas y desfase (ayanamsa) de las cúspides siderales.
        double obliquity = j2000Ecliptic ? J2000Ecliptic.Obliquity(jdUt) + _xx[0] - _xx[1] : _xx[0];
        double armc = _ascmc[SwissEph.SE_ARMC];
        double shift = AngleMath.Normalize180(Placidus.EclipticLongitude(armc, obliquity) - _ascmc[SwissEph.SE_MC]);
        double semiArc = Alcabitius.DegenerateSemiArc(latitude, _ascmc[SwissEph.SE_ASC] + shift);
        ReadOnlySpan<int> houses = [11, 12, 2, 3];
        foreach (int house in houses)
        {
            double cusp = AngleMath.Normalize360(Alcabitius.Cusp(house, armc, obliquity, semiArc) - shift);
            if (!double.IsFinite(cusp)) return false;
            _cusps[house] = cusp;
            _cusps[house > 6 ? house - 6 : house + 6] = AngleMath.Normalize360(cusp + 180.0);
        }

        return true;
    }

    /// <summary>
    /// Posición de una estrella fija de <c>sefstars.txt</c> por nombre tradicional, por designación (<c>,alTau</c>) o
    /// por número de registro (<c>"1"</c>, <c>"2"</c>…). Asigna (nombre devuelto).
    /// </summary>
    public bool TryCalculateFixedStar(double jdUt, string starName, in ZodiacSettings zodiac,
        out FixedStarPosition position, out string? error)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(starName);
        lock (_gate)
        {
            ThrowIfDisposed();
            PrepareFor(jdUt);
            // La longitud sideral es la tropical menos la ayanamsa (igual que en la biblioteca). Se resta aquí para que
            // swe_fixstar2 nunca calcule dentro otra estrella, la de la ayanamsa: se confundirían (PrepareAyanamsaStar).
            // J2000 no es una resta sino una proyección sobre otra eclíptica: esa sí la hace la biblioteca (no usa estrellas).
            double ayanamsa = 0;
            int flags = SwissEph.SEFLG_SWIEPH;
            if (zodiac.IsSidereal && zodiac.Ayanamsa == Ayanamsa.J2000)
            {
                SetSiderealMode((int)zodiac.Ayanamsa);
                flags |= SwissEph.SEFLG_SIDEREAL;
            }
            else if (zodiac.IsSidereal && !TryGetAyanamsa(jdUt, zodiac.Ayanamsa, out ayanamsa, out error))
            {
                position = default;
                return false;
            }

            string name = starName;
            string serr = string.Empty;
            if (_starCache != StarCache.FixedStar)
            {
                // Pone de acuerdo el nombre y los datos de la última estrella antes de pedir la que interesa.
                string first = "1";
                _swe.swe_fixstar2_ut(ref first, jdUt, SwissEph.SEFLG_SWIEPH, _cachedStar, ref serr);
                _starCache = StarCache.FixedStar;
                serr = string.Empty;
            }

            int ret = _swe.swe_fixstar2_ut(ref name, jdUt, flags, _xx, ref serr);
            if (ret < SweOk)
            {
                position = default;
                error = $"{starName}: {Clean(serr)}";
                return false;
            }

            string equatorialName = starName;
            serr = string.Empty;
            ret = _swe.swe_fixstar2_ut(ref equatorialName, jdUt, SwissEph.SEFLG_SWIEPH | SwissEph.SEFLG_EQUATORIAL,
                _xxEquatorial, ref serr);
            if (ret < SweOk)
            {
                position = default;
                error = $"{starName}: {Clean(serr)}";
                return false;
            }

            position = new FixedStarPosition(name.Trim(), AngleMath.Normalize360(_xx[0] - ayanamsa), _xx[1],
                _xxEquatorial[1]);
            error = null;
            return true;
        }
    }

    /// <summary>
    /// Tiempo sidéreo aparente de Greenwich (grados, 0–360) con <c>swe_sidtime</c>: incluye la ecuación de los
    /// equinoccios (nutación). Es la ascensión recta del meridiano de Greenwich.
    /// </summary>
    public double SiderealTime(double jdUt)
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            return AngleMath.Normalize360(_swe.swe_sidtime(jdUt) * 15.0);
        }
    }

    /// <summary>Valor de la ayanamsa (grados) para el instante.</summary>
    public double GetAyanamsa(double jdUt, Ayanamsa ayanamsa)
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            PrepareFor(jdUt);
            if (!TryGetAyanamsa(jdUt, ayanamsa, out double value, out string? error))
                throw new EphemerisException(error!);
            return value;
        }
    }

    /// <summary>Ayanamsa del instante. Llamar dentro de <c>_gate</c> después de <see cref="PrepareFor"/>.</summary>
    private bool TryGetAyanamsa(double jdUt, Ayanamsa ayanamsa, out double value, out string? error)
    {
        SetSiderealMode((int)ayanamsa);
        string serr = string.Empty;
        int ret = _swe.swe_get_ayanamsa_ex_ut(jdUt, SwissEph.SEFLG_SWIEPH, out value, ref serr);
        error = ret < SweOk ? $"swe_get_ayanamsa_ex_ut: {Clean(serr)}" : null;
        return ret >= SweOk;
    }

    /// <summary>
    /// Próximo eclipse solar global desde <paramref name="startJd"/> (<c>swe_sol_eclipse_when_glob</c>) y, en su
    /// máximo, lugar y atributos (<c>swe_sol_eclipse_where</c>).
    /// </summary>
    /// <param name="central">El eje de la sombra toca la Tierra (<c>SE_ECL_CENTRAL</c>).</param>
    /// <param name="tret">10 instantes (ver la documentación de Swiss Ephemeris).</param>
    /// <param name="geopos">Lugar del máximo: [0] longitud, [1] latitud.</param>
    /// <param name="attr">Atributos en el máximo: [0] magnitud, [9] serie de Saros, [10] miembro.</param>
    /// <exception cref="EphemerisException">Error o efemérides no disponibles.</exception>
    internal EclipseType NextSolarEclipse(double startJd, double[] tret, double[] geopos, double[] attr,
        out bool central)
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            PrepareFor(startJd);
            string serr = string.Empty;
            int type;
            try
            {
                type = _swe.swe_sol_eclipse_when_glob(startJd, SwissEph.SEFLG_SWIEPH, 0, tret, false, ref serr);
            }
            catch (IndexOutOfRangeException)
            {
                // La búsqueda cruzó de un fichero .se1 a otro (ver PrepareFor): se reabre y se repite.
                Reopen();
                serr = string.Empty;
                type = _swe.swe_sol_eclipse_when_glob(startJd, SwissEph.SEFLG_SWIEPH, 0, tret, false, ref serr);
            }

            if (startJd < Block18Start && tret[0] > Block18Start - 1)
            {
                // La búsqueda ha cruzado el cambio de fichero (estado corrupto, ver PrepareFor): no hay eclipse antes,
                // así que se repite desde 1800-01-02 con la efeméride limpia (no hay eclipses el 1 de enero de 1800).
                Reopen();
                serr = string.Empty;
                type = _swe.swe_sol_eclipse_when_glob(Math.Max(startJd, Block18Start + 1), SwissEph.SEFLG_SWIEPH, 0,
                    tret, false, ref serr);
                _fileBlock = 0;
            }

            CheckEclipse("swe_sol_eclipse_when_glob", type, serr);
            serr = string.Empty;
            int where = _swe.swe_sol_eclipse_where(tret[0], SwissEph.SEFLG_SWIEPH, geopos, attr, ref serr);
            CheckEclipse("swe_sol_eclipse_where", where, serr);
            central = (type & SwissEph.SE_ECL_CENTRAL) != 0;
            if ((type & SwissEph.SE_ECL_ANNULAR_TOTAL) != 0) return EclipseType.Hybrid;
            if ((type & SwissEph.SE_ECL_TOTAL) != 0) return EclipseType.Total;
            return (type & SwissEph.SE_ECL_ANNULAR) != 0 ? EclipseType.Annular : EclipseType.Partial;
        }
    }

    /// <summary>
    /// Próximo eclipse lunar desde <paramref name="startJd"/> (<c>swe_lun_eclipse_when</c>) y sus magnitudes en el
    /// máximo (<c>swe_lun_eclipse_how</c>).
    /// </summary>
    /// <param name="attr">[0] magnitud umbral, [1] penumbral, [9] serie de Saros, [10] miembro.</param>
    /// <exception cref="EphemerisException">Error o efemérides no disponibles.</exception>
    internal EclipseType NextLunarEclipse(double startJd, double[] tret, double[] attr)
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            PrepareFor(startJd);
            string serr = string.Empty;
            int type;
            try
            {
                type = _swe.swe_lun_eclipse_when(startJd, SwissEph.SEFLG_SWIEPH, 0, tret, false, ref serr);
            }
            catch (IndexOutOfRangeException)
            {
                Reopen();
                serr = string.Empty;
                type = _swe.swe_lun_eclipse_when(startJd, SwissEph.SEFLG_SWIEPH, 0, tret, false, ref serr);
            }

            if (startJd < Block18Start && tret[0] > Block18Start - 1)
            {
                Reopen();
                serr = string.Empty;
                type = _swe.swe_lun_eclipse_when(Math.Max(startJd, Block18Start + 1), SwissEph.SEFLG_SWIEPH, 0, tret,
                    false, ref serr);
                _fileBlock = 0;
            }

            CheckEclipse("swe_lun_eclipse_when", type, serr);
            serr = string.Empty;
            Array.Clear(_geopos);
            int how = _swe.swe_lun_eclipse_how(tret[0], SwissEph.SEFLG_SWIEPH, _geopos, attr, ref serr);
            CheckEclipse("swe_lun_eclipse_how", how, serr);
            if ((type & SwissEph.SE_ECL_TOTAL) != 0) return EclipseType.Total;
            return (type & SwissEph.SE_ECL_PARTIAL) != 0 ? EclipseType.Partial : EclipseType.Penumbral;
        }
    }

    /// <summary>
    /// Punto de la línea central de un eclipse solar en el instante <paramref name="jdUt"/>
    /// (<c>swe_sol_eclipse_where</c>): donde el eje de la sombra corta la superficie de la Tierra. Fuera de la fase
    /// central Swiss Ephemeris devuelve el lugar de máximo eclipse (parcial); por eso se informa de
    /// <paramref name="central"/>. Devuelve false si en ese instante no hay eclipse.
    /// </summary>
    /// <param name="coreDiameterKm">Diámetro de la sombra (umbra o antumbra) en el plano fundamental (km).</param>
    /// <exception cref="EphemerisException">Error de Swiss Ephemeris.</exception>
    public bool TrySolarEclipseCenter(double jdUt, out double latitude, out double longitude, out bool central,
        out double coreDiameterKm)
    {
        lock (_gate)
        {
            ThrowIfDisposed();
            PrepareFor(jdUt);
            string serr = string.Empty;
            int ret = _swe.swe_sol_eclipse_where(jdUt, SwissEph.SEFLG_SWIEPH, _geopos, _eclipseAttr, ref serr);
            CheckEclipse("swe_sol_eclipse_where", ret, serr);
            longitude = _geopos[0];
            latitude = _geopos[1];
            central = (ret & SwissEph.SE_ECL_CENTRAL) != 0;
            coreDiameterKm = Math.Abs(_eclipseAttr[3]);
            return ret != 0;
        }
    }

    /// <summary>
    /// Error explícito si la función falla. serr no sirve para detectar la caída a Moshier: estas funciones dejan en
    /// él mensajes de su búsqueda iterativa aunque terminen bien. <see cref="Eclipses.EclipseSearch"/> lo detecta al
    /// calcular el Sol y la Luna en el máximo con <see cref="Calculate"/>, que rechaza esa caída.
    /// </summary>
    private static void CheckEclipse(string function, int ret, string? serr)
    {
        if (ret < SweOk) throw new EphemerisException($"{function}: {Clean(serr)}");
    }

    public void Dispose()
    {
        lock (_gate)
        {
            if (_disposed) return;
            _disposed = true;
            _swe.swe_close();
            _swe.OnLoadFile -= OnLoadFile;
        }
    }

    private static bool CheckResult(CelestialBody body, int ret, string serr, double[] xx, out string? error)
    {
        if (ret < SweOk)
        {
            error = body == CelestialBody.Eris
                ? $"{body}: falta el fichero ephe/ast136/s136199.se1 ({Clean(serr)})"
                : $"{body}: {Clean(serr)}";
            return false;
        }

        // Si falta un fichero .se1 Swiss Ephemeris recurre a Moshier y solo lo indica en serr: se trata como
        // error para no mostrar posiciones de menor precisión sin avisar.
        if ((ret & SwissEph.SEFLG_SWIEPH) == 0 && !SweCodes.IsAnalytic(body))
        {
            error = $"{body}: fichero de efemérides no disponible ({Clean(serr)})";
            return false;
        }

        // Con un día juliano desmesurado o NaN la biblioteca devuelve NaN sin informar de error.
        if (!double.IsFinite(xx[0]) || !double.IsFinite(xx[1]))
        {
            error = $"{body}: instante fuera de rango";
            return false;
        }

        error = null;
        return true;
    }

    private static string Clean(string? serr) =>
        string.IsNullOrWhiteSpace(serr) ? "error sin descripción" : serr.Replace('\n', ' ').Trim();

    private void OnLoadFile(object? sender, LoadFileEventArgs e)
    {
        // SwissEphNet compone rutas con '\' en todas las plataformas: normalizar y limitar a _ephePath.
        string requested = e.FileName.Replace('\\', '/');
        string root = _ephePath.Replace('\\', '/');
        string relative = requested.StartsWith(root, StringComparison.Ordinal)
            ? requested[root.Length..].TrimStart('/')
            : Path.GetFileName(requested);
        string candidate = Path.GetFullPath(Path.Combine(_ephePath, relative));
        // Con separador: «/x/ephe» no debe aceptar «/x/ephe_otro/…» (p. ej. vía «../ephe_otro»).
        if (!candidate.StartsWith(_ephePath + Path.DirectorySeparatorChar, StringComparison.Ordinal) ||
            !File.Exists(candidate))
            return;

        e.File = new FileStream(candidate, FileMode.Open, FileAccess.Read, FileShare.Read);
    }

    private void ThrowIfDisposed() => ObjectDisposedException.ThrowIf(_disposed, this);
}
