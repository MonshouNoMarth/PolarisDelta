using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Threading;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Timeline;

namespace PolarisDelta.Core.Cycles;

/// <summary>
/// Búsqueda de los instantes exactos de aspecto entre cuerpos en tránsito y puntos fijos (cuerpos y ángulos
/// natales, comienzos de signo) o entre tránsitos.
/// </summary>
/// <remarks>
/// <para>Para cada par se estudia la fase f(t) = λA(t) − λB(t) − θ reducida a (−180°, 180°]. Cada cuerpo en tránsito
/// se muestrea una vez con Swiss Ephemeris (longitud y velocidad, paso de <see cref="SamplingSteps"/>); en cada
/// intervalo se construye el polinomio de Hermite cúbico con los valores y las velocidades de los extremos y se
/// parte por sus puntos críticos, de modo que dos raíces próximas (un bucle retrógrado) no se anulan entre sí.
/// Cada raíz se refina después con Swiss Ephemeris directo (Newton protegido por bisección) hasta 1e-8 días.</para>
/// <para>Con <see cref="CycleQuery.StationOrb"/> &gt; 0 se añaden las estaciones que tocan el aspecto sin cruzarlo:
/// los puntos críticos del Hermite donde la fase da la vuelta a menos del orbe del ángulo, refinados con Swiss
/// Ephemeris (bisección sobre la velocidad relativa hasta 1e-8 días).</para>
/// <para>Las pasadas repetidas por retrogradación se agrupan en series: dos cruces consecutivos del mismo ángulo
/// pertenecen a la misma serie si se producen en sentidos opuestos (directo/retrógrado). Los pares cuya fase está
/// acotada (Sol, Mercurio y Venus entre sí: la elongación nunca da la vuelta) no forman series.</para>
/// <para>Asigna memoria (SwissEphNet ~7 KB por llamada y los resultados): ejecutar en un hilo de fondo
/// (<see cref="CycleSearchJob"/>), nunca en el bucle por frame.</para>
/// </remarks>
public sealed class CycleSearch
{
    /// <summary>Máximo de eventos devueltos: si hay más, se devuelven los primeros en el tiempo.</summary>
    public const int MaxEvents = 50_000;

    /// <summary>Tope de seguridad de eventos en memoria durante la búsqueda.</summary>
    private const int HardLimit = 2_000_000;

    private const double TimeTolerance = 1e-8; // días (~0,9 ms)
    private const int MaxIterations = 60;

    /// <summary>Margen (grados) sobre el orbe de estaciones para el valor del polinomio en el punto crítico.</summary>
    private const double StationMargin = 0.05;

    private readonly EphemerisService _ephemeris;

    public CycleSearch(EphemerisService ephemeris)
    {
        _ephemeris = ephemeris ?? throw new ArgumentNullException(nameof(ephemeris));
    }

    /// <param name="progress">Recibe la fracción completada [0, 1] (desde el hilo de la búsqueda).</param>
    /// <exception cref="ArgumentException">Consulta no válida (<see cref="CycleQuery.Validate"/>).</exception>
    /// <exception cref="EphemerisException">Swiss Ephemeris no pudo calcular un cuerpo (p. ej. fuera de rango).</exception>
    /// <exception cref="OperationCanceledException">Se canceló con <paramref name="cancellation"/>.</exception>
    public CycleSearchResult Run(CycleQuery query, CancellationToken cancellation = default,
        Action<double>? progress = null)
    {
        ArgumentNullException.ThrowIfNull(query);
        if (query.Validate() is string invalid) throw new ArgumentException(invalid, nameof(query));
        var clock = Stopwatch.StartNew();
        ZodiacSettings zodiac = query.Zodiac;

        // 1. Muestreo de cada cuerpo en tránsito.
        CelestialBody[] transits = query.TransitBodies;
        var samples = new Samples[transits.Length];
        long totalSamples = 0;
        for (int i = 0; i < transits.Length; i++)
        {
            samples[i] = new Samples(transits[i], query.StartJd, query.EndJd);
            totalSamples += samples[i].Count;
        }

        long done = 0;
        foreach (Samples s in samples)
        {
            for (int k = 0; k < s.Count; k++)
            {
                if ((k & 255) == 0)
                {
                    cancellation.ThrowIfCancellationRequested();
                    progress?.Invoke(0.85 * done / totalSamples);
                }

                Longitude(s.Start + k * s.Step, s.Body, zodiac, out s.Lon[k], out s.Speed[k]);
                done++;
            }
        }

        // 2. Referencias fijas en el mismo zodiaco: cuerpos natales, ASC/MC natales y comienzos de signo.
        FixedTarget[] fixedTargets = FixedTargets(query, zodiac);

        Span<double> angleBuffer = stackalloc double[2];
        var angles = new List<double>(8);
        var ingressAngles = new List<double>(1) { 0 };
        foreach (AspectType aspect in query.Aspects)
        {
            int n = CycleQuery.PhaseAngles(aspect, angleBuffer);
            for (int k = 0; k < n; k++)
                if (!angles.Contains(angleBuffer[k])) angles.Add(angleBuffer[k]);
        }

        // 3. Raíces por par y ángulo.
        var events = new List<CycleEvent>();
        int pairs = query.PairCount;
        int pairIndex = 0;
        int seriesCount = 0;
        int repeated = 0;
        bool truncated = false;
        var pairEvents = new List<CycleEvent>();
        var stations = new List<CycleEvent>();
        int stationCount = 0;
        for (int a = 0; a < transits.Length; a++)
        {
            for (int b = 0; b < fixedTargets.Length + transits.Length; b++)
            {
                bool isFixed = b < fixedTargets.Length;
                int tb = b - fixedTargets.Length;
                if (!isFixed && (!query.IncludeTransitPairs || tb <= a)) continue;

                cancellation.ThrowIfCancellationRequested();
                progress?.Invoke(0.85 + 0.15 * pairIndex / pairs);
                pairIndex++;

                Pair pair = isFixed
                    ? new Pair(samples[a], null, fixedTargets[b])
                    : new Pair(samples[a], samples[tb],
                        new FixedTarget(CycleTargetKind.TransitBody, transits[tb], default, default, 0));
                List<double> pairAngles = isFixed && fixedTargets[b].Kind == CycleTargetKind.SignIngress
                    ? ingressAngles
                    : angles;
                foreach (double angle in pairAngles)
                {
                    pairEvents.Clear();
                    stations.Clear();
                    FindRoots(pair, angle, query.EndJd, zodiac, query.StationOrb, pairEvents, stations);
                    GroupSeries(pairEvents, pair.Bounded, ref seriesCount, ref repeated);
                    events.AddRange(pairEvents);
                    events.AddRange(stations);
                    if (events.Count > HardLimit)
                        throw new ArgumentException(
                            "Demasiados eventos (más de 2 millones): reduce el rango o los cuerpos rápidos.",
                            nameof(query));
                }
            }
        }

        events.Sort(static (x, y) => x.JulianDayUt.CompareTo(y.JulianDayUt));
        if (events.Count > MaxEvents)
        {
            truncated = true;
            events.RemoveRange(MaxEvents, events.Count - MaxEvents);
        }
        double maxResidual = 0;
        foreach (CycleEvent e in events)
        {
            if (e.IsStation) stationCount++;
            else maxResidual = Math.Max(maxResidual, e.ResidualArcsec);
        }

        progress?.Invoke(1);
        return new CycleSearchResult(query, events.ToArray(), seriesCount, repeated, maxResidual, truncated,
            clock.Elapsed, stationCount);
    }

    /// <param name="stationOrb">Orbe (grados) de las estaciones sin cruce; 0 = no se buscan.</param>
    private void FindRoots(Pair pair, double angle, double endJd, ZodiacSettings zodiac, double stationOrb,
        List<CycleEvent> output, List<CycleEvent> stations)
    {
        Samples grid = pair.Grid;
        double h = grid.Step;
        pair.Phase(0, out double phase0, out double rate0);
        Span<double> breaks = stackalloc double[4];
        for (int k = 0; k + 1 < grid.Count; k++)
        {
            double t0 = grid.Start + k * h;
            pair.Phase(k + 1, out double phase1, out double rate1);
            if (t0 >= endJd) break;

            double g0 = AngleMath.Normalize180(phase0 - angle);
            double g1 = g0 + AngleMath.Normalize180(phase1 - phase0);
            phase0 = phase1;
            double m0 = rate0 * h;
            double m1 = rate1 * h;
            rate0 = rate1;
            // Cota rápida: lejos de 0 y con poca variación el polinomio no puede cruzar.
            if (Math.Min(Math.Abs(g0), Math.Abs(g1)) > Math.Abs(g1 - g0) + Math.Abs(m0) + Math.Abs(m1) + stationOrb)
                continue;

            // p(s) = c3 s³ + c2 s² + c1 s + c0 en s ∈ [0, 1].
            double c3 = 2 * g0 + m0 - 2 * g1 + m1;
            double c2 = -3 * g0 - 2 * m0 + 3 * g1 - m1;
            double c1 = m0;
            double c0 = g0;
            int nb = CriticalPoints(c3, c2, c1, breaks);
            if (stationOrb > 0)
            {
                // Puntos críticos interiores donde la fase se da la vuelta antes de alcanzar el ángulo: mínimo con
                // valor positivo o máximo con valor negativo, dentro del orbe (margen por el error del polinomio).
                for (int i = 1; i + 1 < nb; i++)
                {
                    double sc = breaks[i];
                    double pc = Cubic(c3, c2, c1, c0, sc);
                    double curvature = 6 * c3 * sc + 2 * c2;
                    if (Math.Abs(pc) > stationOrb + StationMargin || pc * curvature <= 0) continue;
                    if (RefineStation(pair, angle, zodiac, t0 + breaks[i - 1] * h, t0 + breaks[i + 1] * h, stationOrb,
                            out CycleEvent st) && st.JulianDayUt >= grid.Start && st.JulianDayUt <= endJd &&
                        (stations.Count == 0 || Math.Abs(stations[^1].JulianDayUt - st.JulianDayUt) > 1e-3))
                        stations.Add(st);
                }
            }
            for (int i = 0; i + 1 < nb; i++)
            {
                double u = breaks[i];
                double v = breaks[i + 1];
                double pu = Cubic(c3, c2, c1, c0, u);
                double pv = Cubic(c3, c2, c1, c0, v);
                if (!((pu < 0 && pv >= 0) || (pu > 0 && pv <= 0))) continue;

                double s = BisectCubic(c3, c2, c1, c0, u, v, pu);
                double ta = t0 + u * h;
                double tb = t0 + v * h;
                if (Refine(pair, angle, zodiac, t0 + s * h, ta, tb, out CycleEvent e) && e.JulianDayUt >= grid.Start &&
                    e.JulianDayUt <= endJd)
                {
                    if (output.Count > 0 && Math.Abs(output[^1].JulianDayUt - e.JulianDayUt) < 1e-5) continue;
                    output.Add(e);
                }
            }
        }
    }

    /// <summary>Newton protegido por bisección sobre la función real (Swiss Ephemeris).</summary>
    private bool Refine(Pair pair, double angle, ZodiacSettings zodiac, double guess, double ta, double tb,
        out CycleEvent result)
    {
        double fa = Evaluate(pair, angle, zodiac, ta, out _, out _, out _, out _);
        double fb = Evaluate(pair, angle, zodiac, tb, out _, out _, out _, out _);
        bool bracketed = (fa < 0 && fb >= 0) || (fa > 0 && fb <= 0);
        double t = guess;
        for (int i = 0; i < MaxIterations; i++)
        {
            double f = Evaluate(pair, angle, zodiac, t, out _, out double sa, out _, out double sb);
            double rate = sa - sb;
            double next = rate != 0 ? t - f / rate : double.NaN;
            if (bracketed)
            {
                if ((f < 0) == (fa < 0))
                {
                    ta = t;
                    fa = f;
                }
                else
                {
                    tb = t;
                }

                if (double.IsNaN(next) || next <= Math.Min(ta, tb) || next >= Math.Max(ta, tb)) next = 0.5 * (ta + tb);
            }
            else if (double.IsNaN(next) || Math.Abs(next - guess) > 1)
            {
                break;
            }

            if (Math.Abs(next - t) < TimeTolerance || (bracketed && Math.Abs(tb - ta) < TimeTolerance))
            {
                t = next;
                double residual = Math.Abs(Evaluate(pair, angle, zodiac, t, out double la, out sa, out double lb,
                    out sb)) * 3600;
                // Sin horquilla (contacto tangente) solo se acepta si la función realmente llega a 0.
                if (!bracketed && residual > 0.01) break;
                FixedTarget target = pair.Target;
                result = new CycleEvent(t, pair.A.Body, target.Kind, target.Body, target.Angle, target.Sign, angle,
                    AspectOf(angle), la, sa, lb, sb, residual);
                return true;
            }

            t = next;
        }

        result = default;
        return false;
    }

    /// <summary>
    /// Estación de la fase en [ta, tb] (bisección sobre la velocidad relativa real); válida si se queda a menos de
    /// <paramref name="orb"/> del ángulo y se da la vuelta sin cruzarlo.
    /// </summary>
    private bool RefineStation(Pair pair, double angle, ZodiacSettings zodiac, double ta, double tb, double orb,
        out CycleEvent result)
    {
        result = default;
        Evaluate(pair, angle, zodiac, ta, out _, out double sa, out _, out double sb);
        double ra = sa - sb;
        Evaluate(pair, angle, zodiac, tb, out _, out sa, out _, out sb);
        double rb = sa - sb;
        if (ra == 0 || rb == 0 || (ra < 0) == (rb < 0)) return false;

        bool minimum = ra < 0; // la fase baja y luego sube
        for (int i = 0; i < MaxIterations && tb - ta > TimeTolerance; i++)
        {
            double m = 0.5 * (ta + tb);
            Evaluate(pair, angle, zodiac, m, out _, out sa, out _, out sb);
            double rm = sa - sb;
            if ((rm < 0) == (ra < 0)) ta = m;
            else tb = m;
        }

        double t = 0.5 * (ta + tb);
        double g = Evaluate(pair, angle, zodiac, t, out double la, out sa, out double lb, out sb);
        if (Math.Abs(g) > orb || (minimum ? g <= 0 : g >= 0)) return false;

        FixedTarget target = pair.Target;
        result = new CycleEvent(t, pair.A.Body, target.Kind, target.Body, target.Angle, target.Sign, angle,
            AspectOf(angle), la, sa, lb, sb, 0, isStation: true);
        return true;
    }

    private double Evaluate(Pair pair, double angle, ZodiacSettings zodiac, double t, out double lonA,
        out double speedA, out double lonB, out double speedB)
    {
        Longitude(t, pair.A.Body, zodiac, out lonA, out speedA);
        if (pair.B is null)
        {
            lonB = pair.Target.Longitude;
            speedB = 0;
        }
        else
        {
            Longitude(t, pair.B.Body, zodiac, out lonB, out speedB);
        }

        return AngleMath.Normalize180(lonA - lonB - angle);
    }

    private void Longitude(double jd, CelestialBody body, ZodiacSettings zodiac, out double lon, out double speed)
    {
        if (!_ephemeris.TryCalculateLongitude(jd, body, zodiac, out lon, out speed, out string? error))
            throw new EphemerisException(error!);
    }

    /// <summary>Referencias de longitud fija de la consulta, en el orden de la tabla y el mapa (acción puntual).</summary>
    private FixedTarget[] FixedTargets(CycleQuery query, ZodiacSettings zodiac)
    {
        var targets = new List<FixedTarget>();
        foreach (CelestialBody body in query.NatalBodies)
        {
            Longitude(query.NatalJulianDayUt!.Value, body, zodiac, out double lon, out _);
            targets.Add(new FixedTarget(CycleTargetKind.NatalBody, body, default, default, lon));
        }

        if (query.NatalAngles.Length > 0)
        {
            // Porfirio: el ASC y el MC no dependen del sistema y Porfirio no falla en latitudes polares.
            HouseCusps houses = _ephemeris.CalculateHouses(query.NatalJulianDayUt!.Value, query.NatalLocation!.Value,
                HouseSystem.Porphyry, zodiac);
            foreach (ChartAngle angle in query.NatalAngles)
            {
                double lon = angle == ChartAngle.Ascendant ? houses.Ascendant : houses.Midheaven;
                targets.Add(new FixedTarget(CycleTargetKind.NatalAngle, default, angle, default, lon));
            }
        }

        for (int i = 0; i < query.IngressCount; i++)
        {
            ZodiacSign sign = CycleQuery.IngressSign(query.Ingresses, i);
            targets.Add(new FixedTarget(CycleTargetKind.SignIngress, default, default, sign, 30.0 * (int)sign));
        }

        return targets.ToArray();
    }

    /// <summary>Agrupa en series los cruces de un par y ángulo (ya ordenados) y numera sus pasadas.</summary>
    private static void GroupSeries(List<CycleEvent> events, bool bounded, ref int seriesCount, ref int repeated)
    {
        int start = 0;
        for (int i = 1; i <= events.Count; i++)
        {
            bool sameSeries = i < events.Count && !bounded &&
                              Math.Sign(events[i].RelativeSpeed) != Math.Sign(events[i - 1].RelativeSpeed) &&
                              events[i].RelativeSpeed != 0;
            if (sameSeries) continue;

            int count = i - start;
            for (int k = 0; k < count; k++)
                events[start + k] = events[start + k].WithPass(k + 1, count);
            if (count > 0) seriesCount++;
            if (count > 1) repeated++;
            start = i;
        }
    }

    internal static AspectType AspectOf(double phaseAngle) => phaseAngle switch
    {
        0 => AspectType.Conjunction,
        60 or 300 => AspectType.Sextile,
        90 or 270 => AspectType.Square,
        120 or 240 => AspectType.Trine,
        _ => AspectType.Opposition,
    };

    /// <summary>Extremos [0, 1] y puntos críticos del cúbico dentro de (0, 1), ordenados.</summary>
    private static int CriticalPoints(double c3, double c2, double c1, Span<double> result)
    {
        int n = 0;
        result[n++] = 0;
        // p'(s) = 3c3 s² + 2c2 s + c1
        double qa = 3 * c3;
        double qb = 2 * c2;
        double r1 = double.NaN;
        double r2 = double.NaN;
        if (Math.Abs(qa) < 1e-14)
        {
            if (Math.Abs(qb) > 1e-14) r1 = -c1 / qb;
        }
        else
        {
            double disc = qb * qb - 4 * qa * c1;
            if (disc >= 0)
            {
                double sq = Math.Sqrt(disc);
                double q = -0.5 * (qb + (qb >= 0 ? sq : -sq));
                r1 = q / qa;
                r2 = q != 0 ? c1 / q : double.NaN;
                if (r2 < r1) (r1, r2) = (r2, r1);
            }
        }

        if (r1 > 0 && r1 < 1) result[n++] = r1;
        if (r2 > 0 && r2 < 1 && r2 != r1) result[n++] = r2;
        result[n++] = 1;
        return n;
    }

    private static double Cubic(double c3, double c2, double c1, double c0, double s) => ((c3 * s + c2) * s + c1) * s + c0;

    private static double BisectCubic(double c3, double c2, double c1, double c0, double u, double v, double pu)
    {
        for (int i = 0; i < 50; i++)
        {
            double m = 0.5 * (u + v);
            double pm = Cubic(c3, c2, c1, c0, m);
            if ((pm < 0) == (pu < 0) && pm != 0)
            {
                u = m;
                pu = pm;
            }
            else
            {
                v = m;
            }
        }

        return 0.5 * (u + v);
    }

    /// <summary>Muestras equiespaciadas de longitud y velocidad de un cuerpo en el zodiaco de la búsqueda.</summary>
    private sealed class Samples
    {
        public Samples(CelestialBody body, double start, double end)
        {
            Body = body;
            Step = SamplingSteps.For(body, topocentric: false);
            Start = start;
            // Dos muestras de margen tras el final: los pares interpolan el cuerpo de paso más largo.
            Count = (int)Math.Ceiling((end - start) / Step) + 3;
            Lon = new double[Count];
            Speed = new double[Count];
        }

        public CelestialBody Body { get; }
        public double Start { get; }
        public double Step { get; }
        public int Count { get; }
        public double[] Lon { get; }
        public double[] Speed { get; }

        /// <summary>Hermite cúbico (desenrollando 360° → 0°) en un instante cubierto.</summary>
        public double Evaluate(double jd, out double speed)
        {
            double u = (jd - Start) / Step;
            int k = Math.Clamp((int)Math.Floor(u), 0, Count - 2);
            double lon0 = Lon[k];
            double lon1 = lon0 + AngleMath.Normalize180(Lon[k + 1] - lon0);
            return Interpolation.Hermite(lon0, Speed[k], lon1, Speed[k + 1], u - k, Step, out speed);
        }
    }

    /// <summary>Referencia de un par: tipo, identidad y longitud (si es fija) en el zodiaco de la búsqueda.</summary>
    private readonly record struct FixedTarget(
        CycleTargetKind Kind, CelestialBody Body, ChartAngle Angle, ZodiacSign Sign, double Longitude);

    /// <summary>Par tránsito → referencia sobre la rejilla del cuerpo de paso más corto.</summary>
    private sealed class Pair
    {
        public Pair(Samples a, Samples? b, FixedTarget target)
        {
            A = a;
            B = b;
            Target = target;
            Grid = b is not null && b.Step < a.Step ? b : a;
            Bounded = b is not null && IsInner(a.Body) && IsInner(b.Body);
        }

        public Samples A { get; }
        public Samples? B { get; }
        /// <summary>Referencia; su longitud solo vale si <see cref="B"/> es null (referencia fija).</summary>
        public FixedTarget Target { get; }
        public Samples Grid { get; }

        /// <summary>Fase acotada: Sol, Mercurio y Venus entre sí nunca completan un ciclo de 360°.</summary>
        public bool Bounded { get; }

        public void Phase(int k, out double phase, out double rate)
        {
            if (B is null)
            {
                phase = A.Lon[k] - Target.Longitude;
                rate = A.Speed[k];
                return;
            }

            double t = Grid.Start + k * Grid.Step;
            double lonA, speedA, lonB, speedB;
            if (ReferenceEquals(Grid, A))
            {
                lonA = A.Lon[k];
                speedA = A.Speed[k];
                lonB = B.Evaluate(t, out speedB);
            }
            else
            {
                lonB = B.Lon[k];
                speedB = B.Speed[k];
                lonA = A.Evaluate(t, out speedA);
            }

            phase = lonA - lonB;
            rate = speedA - speedB;
        }

        private static bool IsInner(CelestialBody body) =>
            body is CelestialBody.Sun or CelestialBody.Mercury or CelestialBody.Venus;
    }
}
