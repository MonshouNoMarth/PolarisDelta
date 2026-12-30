using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Timeline;

namespace PolarisDelta.Core.AstroMap;

/// <summary>
/// Líneas de astrocartografía (MC, IC, ascendente y descendente) y, si se da un lugar, de Espacio Local (acimut y
/// círculo máximo de cada cuerpo desde ese lugar) de los cuerpos de un <see cref="ChartFrame"/>, en buffers preasignados que se sobrescriben en cada <see cref="Compute"/> (Zero-GC: apto para el bucle por frame).
/// </summary>
public sealed class AstroMapLines
{
    private readonly CelestialBody[] _bodies;
    private readonly double[] _midheaven;
    private readonly double[] _rightAscension;
    private readonly double[] _declination;
    private readonly int[] _curveCount;
    private readonly double[] _latitudes;
    private readonly double[] _rising;
    private readonly double[] _setting;
    private readonly double[] _azimuth;
    private readonly double[] _altitude;
    private readonly double[] _spaceLatitudes;
    private readonly double[] _spaceLongitudes;

    public AstroMapLines(int bodyCapacity = ChartFrame.MaxBodies)
    {
        _bodies = new CelestialBody[bodyCapacity];
        _midheaven = new double[bodyCapacity];
        _rightAscension = new double[bodyCapacity];
        _declination = new double[bodyCapacity];
        _curveCount = new int[bodyCapacity];
        _latitudes = new double[bodyCapacity * AstroCartography.MaxCurvePoints];
        _rising = new double[bodyCapacity * AstroCartography.MaxCurvePoints];
        _setting = new double[bodyCapacity * AstroCartography.MaxCurvePoints];
        _azimuth = new double[bodyCapacity];
        _altitude = new double[bodyCapacity];
        _spaceLatitudes = new double[bodyCapacity * LocalSpace.GreatCirclePoints];
        _spaceLongitudes = new double[bodyCapacity * LocalSpace.GreatCirclePoints];
    }

    /// <summary>Cuerpos calculados en el último <see cref="Compute"/>.</summary>
    public int Count { get; private set; }

    /// <summary>Día juliano UT del último cálculo.</summary>
    public double JulianDayUt { get; private set; }

    /// <summary>Tiempo sidéreo aparente de Greenwich usado (grados).</summary>
    public double SiderealTime { get; private set; }

    /// <summary>True si el último cálculo incluyó Espacio Local.</summary>
    public bool HasLocalSpace { get; private set; }

    /// <summary>Lugar de origen del Espacio Local (válido si <see cref="HasLocalSpace"/>).</summary>
    public GeoLocation LocalSpaceOrigin { get; private set; }

    /// <summary>Acimut (grados desde el norte hacia el este) del cuerpo visto desde <see cref="LocalSpaceOrigin"/>.</summary>
    public double AzimuthAt(int index) => _azimuth[index];

    /// <summary>Altura verdadera (grados) del cuerpo visto desde <see cref="LocalSpaceOrigin"/>.</summary>
    public double AltitudeAt(int index) => _altitude[index];

    /// <summary>Latitudes del círculo máximo de Espacio Local (0° a 360° desde el origen, rumbo = acimut).</summary>
    public ReadOnlySpan<double> LocalSpaceLatitudes(int index) =>
        HasLocalSpace ? _spaceLatitudes.AsSpan(index * LocalSpace.GreatCirclePoints, LocalSpace.GreatCirclePoints) : [];

    /// <summary>Longitudes del círculo máximo de Espacio Local, punto a punto con <see cref="LocalSpaceLatitudes"/>.</summary>
    public ReadOnlySpan<double> LocalSpaceLongitudes(int index) =>
        HasLocalSpace ? _spaceLongitudes.AsSpan(index * LocalSpace.GreatCirclePoints, LocalSpace.GreatCirclePoints) : [];

    public CelestialBody BodyAt(int index) => _bodies[index];

    /// <summary>Ascensión recta de la fecha (grados) del cuerpo <paramref name="index"/>.</summary>
    public double RightAscensionAt(int index) => _rightAscension[index];

    /// <summary>Declinación (grados) del cuerpo <paramref name="index"/>.</summary>
    public double DeclinationAt(int index) => _declination[index];

    /// <summary>Longitud geográfica (−180°, 180°] de la línea MC (la IC está a 180°).</summary>
    public double MidheavenLongitude(int index) => _midheaven[index];

    /// <summary>Longitud geográfica (−180°, 180°] de la línea IC.</summary>
    public double ImumCoeliLongitude(int index) => AngleMath.Normalize180(_midheaven[index] + 180.0);

    /// <summary>Latitudes de la curva de horizonte (ver <see cref="AstroCartography.HorizonCurve"/>).</summary>
    public ReadOnlySpan<double> CurveLatitudes(int index) =>
        _latitudes.AsSpan(index * AstroCartography.MaxCurvePoints, _curveCount[index]);

    /// <summary>Longitudes de la línea del ascendente, punto a punto con <see cref="CurveLatitudes"/>.</summary>
    public ReadOnlySpan<double> AscendantLongitudes(int index) =>
        _rising.AsSpan(index * AstroCartography.MaxCurvePoints, _curveCount[index]);

    /// <summary>Longitudes de la línea del descendente, punto a punto con <see cref="CurveLatitudes"/>.</summary>
    public ReadOnlySpan<double> DescendantLongitudes(int index) =>
        _setting.AsSpan(index * AstroCartography.MaxCurvePoints, _curveCount[index]);

    /// <summary>
    /// Calcula las líneas de todos los cuerpos de <paramref name="frame"/> (como mucho la capacidad). Requiere un
    /// frame geocéntrico con datos ecuatoriales (<see cref="ChartFrame.HasEquatorial"/>), es decir, evaluado por un
    /// <see cref="SkyTimeline"/> sin observador topocéntrico. Sin asignaciones.
    /// </summary>
    /// <param name="localSpaceOrigin">Lugar del Espacio Local; null para no calcularlo.</param>
    /// <exception cref="InvalidOperationException">El frame no trae datos ecuatoriales o es topocéntrico.</exception>
    public void Compute(ChartFrame frame, GeoLocation? localSpaceOrigin = null)
    {
        ArgumentNullException.ThrowIfNull(frame);
        if (!frame.HasEquatorial || frame.IsTopocentric)
            throw new InvalidOperationException(
                "La astrocartografía necesita un frame geocéntrico con ascensión recta y tiempo sidéreo.");

        ReadOnlySpan<BodyPosition> positions = frame.Positions;
        ReadOnlySpan<double> rightAscensions = frame.RightAscensions;
        int n = Math.Min(positions.Length, _bodies.Length);
        double theta = frame.SiderealTime;
        for (int i = 0; i < n; i++)
        {
            double ra = rightAscensions[i];
            double dec = positions[i].Declination;
            _bodies[i] = positions[i].Body;
            _rightAscension[i] = ra;
            _declination[i] = dec;
            _midheaven[i] = AstroCartography.MidheavenLongitude(ra, theta);
            int offset = i * AstroCartography.MaxCurvePoints;
            _curveCount[i] = AstroCartography.HorizonCurve(ra, dec, theta,
                _latitudes.AsSpan(offset, AstroCartography.MaxCurvePoints),
                _rising.AsSpan(offset, AstroCartography.MaxCurvePoints),
                _setting.AsSpan(offset, AstroCartography.MaxCurvePoints));

            if (localSpaceOrigin is GeoLocation origin)
            {
                double az = LocalSpace.Azimuth(ra, dec, theta, origin.Latitude, origin.Longitude, out double alt);
                _azimuth[i] = az;
                _altitude[i] = alt;
                int o = i * LocalSpace.GreatCirclePoints;
                LocalSpace.GreatCircle(origin.Latitude, origin.Longitude, az,
                    _spaceLatitudes.AsSpan(o, LocalSpace.GreatCirclePoints),
                    _spaceLongitudes.AsSpan(o, LocalSpace.GreatCirclePoints));
            }
        }

        HasLocalSpace = localSpaceOrigin.HasValue;
        LocalSpaceOrigin = localSpaceOrigin.GetValueOrDefault();

        Count = n;
        JulianDayUt = frame.JulianDayUt;
        SiderealTime = theta;
    }

    /// <summary>Índice del cuerpo en el último cálculo, o −1.</summary>
    public int IndexOf(CelestialBody body)
    {
        for (int i = 0; i < Count; i++)
            if (_bodies[i] == body) return i;
        return -1;
    }
}
