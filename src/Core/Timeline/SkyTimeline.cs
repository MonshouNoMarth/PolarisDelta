using System;
using System.Collections.Generic;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;

namespace PolarisDelta.Core.Timeline;

/// <summary>
/// Ventana de posiciones precalculadas con Swiss Ephemeris para mover el tiempo sin llamar a la efeméride en
/// cada frame (SwissEphNet asigna ~7 KB por <c>swe_calc_ut</c>).
/// </summary>
/// <remarks>
/// <para><see cref="Build"/> muestrea [centro − <see cref="SkyTimelineOptions.HalfSpanDays"/>, centro +
/// semiamplitud] y asigna memoria (dentro de SwissEphNet): llamarlo en acciones puntuales o en un hilo de fondo
/// (<see cref="StreamingSkyTimeline"/>). <see cref="TryEvaluate"/> no asigna.</para>
/// <para>Las posiciones se guardan en tropical; el modo sideral se obtiene restando la ayanamsa interpolada, que
/// es exactamente lo que hace Swiss Ephemeris con <c>SEFLG_SIDEREAL</c>. Por eso cambiar Tropical ↔ Sideral es
/// instantáneo.</para>
/// </remarks>
public sealed class SkyTimeline
{
    private readonly EphemerisService _ephemeris;
    private readonly BodySeries[] _series;
    private readonly AyanamsaSeries _ayanamsa;
    private readonly SiderealTimeSeries _siderealTime;
    private readonly HouseSeries? _houses;
    private readonly HouseSeries? _housesJ2000;

    public SkyTimeline(EphemerisService ephemeris, SkyTimelineOptions options)
    {
        _ephemeris = ephemeris ?? throw new ArgumentNullException(nameof(ephemeris));
        Options = options ?? throw new ArgumentNullException(nameof(options));
        options.Validate();

        double span = 2 * options.HalfSpanDays;
        bool topo = options.Topocentric.HasValue;
        _series = new BodySeries[options.Bodies.Length];
        for (int i = 0; i < _series.Length; i++)
            _series[i] = new BodySeries(options.Bodies[i], SamplingSteps.For(options.Bodies[i], topo), span);
        _ayanamsa = new AyanamsaSeries(options.Ayanamsa, span);
        _siderealTime = new SiderealTimeSeries(span);
        if (options.HouseLocation is GeoLocation location)
                {
            _houses = new HouseSeries(location, options.HouseSystem, span, ZodiacSettings.Tropical);
            if (options.Ayanamsa == Ayanamsa.J2000)
                _housesJ2000 = new HouseSeries(location, options.HouseSystem, span, ZodiacSettings.Sidereal(Ayanamsa.J2000));
        }
    }

    public SkyTimelineOptions Options { get; }

    public bool IsBuilt { get; private set; }

    public double CenterJd { get; private set; }

    /// <summary>Primer instante evaluable (día juliano UT).</summary>
    public double StartJd { get; private set; }

    /// <summary>Último instante evaluable (día juliano UT).</summary>
    public double EndJd { get; private set; }

    /// <summary>Cuerpos que no se pudieron calcular en la última construcción, con el mensaje de error.</summary>
    public string[] Unavailable { get; private set; } = [];

    /// <summary>Recalcula la ventana alrededor de <paramref name="centerJd"/>. Asigna memoria; no usar por frame.</summary>
    public void Build(double centerJd) => Build(centerJd, Options.HalfSpanDays);

    /// <summary>
    /// Como <see cref="Build(double)"/>, pero con una semiamplitud menor que la de las opciones (los buffers ya están
    /// dimensionados para la completa): una ventana corta se calcula en una fracción del tiempo y basta para mostrar
    /// el instante mientras la completa se precalcula en segundo plano. Mismo muestreo: misma precisión.
    /// </summary>
    public void Build(double centerJd, double halfSpanDays)
    {
        if (!(halfSpanDays > 0)) throw new ArgumentOutOfRangeException(nameof(halfSpanDays), halfSpanDays, "Debe ser positiva.");
        halfSpanDays = Math.Min(halfSpanDays, Options.HalfSpanDays);
        IsBuilt = false;
        double start = centerJd - halfSpanDays;
        double end = centerJd + halfSpanDays;
        var unavailable = new List<string>();
        foreach (BodySeries s in _series)
        {
            s.Build(_ephemeris, start, end, Options.Topocentric);
            if (!s.Available) unavailable.Add(s.Error ?? s.Body.ToString());
        }

        _ayanamsa.Build(_ephemeris, start, end);
        _siderealTime.Build(_ephemeris, start, end);
        _houses?.Build(_ephemeris, start, end);
        _housesJ2000?.Build(_ephemeris, start, end);

        Unavailable = unavailable.ToArray();
        CenterJd = centerJd;
        StartJd = start;
        EndJd = end;
        IsBuilt = true;
    }

    public bool Covers(double jd) => IsBuilt && jd >= StartJd && jd <= EndJd;

    /// <summary>
    /// Rellena <paramref name="frame"/> para el instante <paramref name="jd"/>. Sin asignaciones.
    /// Si se pasa <paramref name="natal"/>, la carta se trata como tránsitos: las casas son las natales y los
    /// aspectos son tránsito → natal. Devuelve false si el instante está fuera de la ventana.
    /// </summary>
    public bool TryEvaluate(double jd, ZodiacMode mode, ChartFrame frame, ChartFrame? natal = null)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (!Covers(jd)) return false;

        bool sidereal = mode == ZodiacMode.Sidereal;
        double rate = 0;
        double ayanamsa = sidereal ? _ayanamsa.Evaluate(jd, out rate) : 0;

        // J2000 no es un desplazamiento en longitud: proyecta sobre la eclíptica fija de J2000, como Swiss Ephemeris.
        bool j2000 = sidereal && Options.Ayanamsa == Ayanamsa.J2000;

        Span<BodyPosition> buffer = frame.PositionBuffer;
        Span<double> rightAscensions = frame.RightAscensionBuffer;
        int n = 0;
        foreach (BodySeries s in _series)
        {
            if (!s.Available || n >= buffer.Length) continue;
            BodyPosition p = s.Evaluate(jd);
            rightAscensions[n] = s.EvaluateRightAscension(jd);
            if (j2000)
            {
                J2000Ecliptic.FromDate(jd, ayanamsa, p.Longitude, p.Latitude, out double lon, out double lat);
                buffer[n++] = new BodyPosition(p.Body, lon, lat, p.DistanceAu, p.LongitudeSpeed - rate, p.Declination);
                continue;
            }

            buffer[n++] = sidereal
                ? new BodyPosition(p.Body, AngleMath.Normalize360(p.Longitude - ayanamsa), p.Latitude, p.DistanceAu,
                    p.LongitudeSpeed - rate, p.Declination)
                : p;
        }

        frame.SetCount(n);
        frame.JulianDayUt = jd;
        frame.Zodiac = sidereal ? ZodiacSettings.Sidereal(Options.Ayanamsa) : ZodiacSettings.Tropical;
        frame.AyanamsaValue = ayanamsa;
        frame.SetEquatorial(true, _siderealTime.Evaluate(jd), Options.Topocentric.HasValue);

        if (natal is not null)
        {
            frame.SetHouses(false, default);
            frame.AssignHouses(natal.HasHouses, natal.Houses);
            frame.ComputeAspectsTo(natal, Options.AspectBodies, Options.Aspects);
            return true;
        }

        HouseCusps houses = default;
        HouseSeries? series = j2000 ? _housesJ2000 : _houses;
        bool hasHouses = series is not null && series.TryEvaluate(jd, j2000 ? 0 : ayanamsa, out houses);
        frame.SetHouses(hasHouses, houses);
        frame.AssignHouses(hasHouses, houses);
        frame.ComputeAspectsWithin(Options.AspectBodies, Options.Aspects);
        return true;
    }
}
