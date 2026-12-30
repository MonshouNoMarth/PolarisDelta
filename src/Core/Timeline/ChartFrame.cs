using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Modules;

namespace PolarisDelta.Core.Timeline;

/// <summary>
/// Estado de una carta en un instante, en buffers preasignados que se sobrescriben en cada frame (Zero-GC).
/// Lo rellena <see cref="SkyTimeline"/> (cielo en movimiento) o <see cref="CopyFrom"/> (carta fija, p. ej.
/// la natal). La capa de presentación solo lo lee.
/// </summary>
public sealed class ChartFrame
{
    private readonly BodyPosition[] _positions;
    private readonly int[] _houseOfBody;
    private readonly double[] _rightAscensions;
    private readonly Aspect[] _aspects;
    private readonly BodyPosition[] _aspectScratch;
    private readonly FixedStarPosition[] _stars = new FixedStarPosition[MaxFixedStars];
    private readonly FixedStarPosition[] _royalStars = new FixedStarPosition[Stars.RoyalStars.Count];

    /// <summary>Cuerpos por carta admitidos por defecto (y máximo de <see cref="SkyTimelineOptions.Bodies"/>).</summary>
    public const int MaxBodies = 16;

    /// <summary>Estrellas fijas que puede llevar una carta copiada con <see cref="CopyFrom"/>.</summary>
    public const int MaxFixedStars = 8;

    public ChartFrame(int bodyCapacity = MaxBodies, int aspectCapacity = 160)
    {
        _positions = new BodyPosition[bodyCapacity];
        _houseOfBody = new int[bodyCapacity];
        _rightAscensions = new double[bodyCapacity];
        _aspects = new Aspect[aspectCapacity];
        _aspectScratch = new BodyPosition[bodyCapacity];
    }

    /// <summary>Instante (día juliano UT) de la carta.</summary>
    public double JulianDayUt { get; internal set; }

    public ZodiacSettings Zodiac { get; internal set; }

    /// <summary>Ayanamsa aplicada (0 en tropical).</summary>
    public double AyanamsaValue { get; internal set; }

    public int Count { get; private set; }

    public ReadOnlySpan<BodyPosition> Positions => _positions.AsSpan(0, Count);

    /// <summary>Casa (1–12) de cada posición; 0 si la carta no tiene casas de referencia.</summary>
    public ReadOnlySpan<int> HouseOfBody => _houseOfBody.AsSpan(0, Count);

    /// <summary>
    /// True si el frame trae <see cref="RightAscensions"/> y <see cref="SiderealTime"/> (lo rellena
    /// <see cref="SkyTimeline"/>; una carta copiada con <see cref="CopyFrom"/> no los trae).
    /// </summary>
    public bool HasEquatorial { get; private set; }

    /// <summary>Ascensión recta de la fecha (grados, 0–360) de cada posición; no depende del zodiaco.</summary>
    public ReadOnlySpan<double> RightAscensions => _rightAscensions.AsSpan(0, HasEquatorial ? Count : 0);

    /// <summary>Tiempo sidéreo aparente de Greenwich (grados, 0–360). Válido solo si <see cref="HasEquatorial"/>.</summary>
    public double SiderealTime { get; private set; }

    /// <summary>Posiciones vistas desde un observador (paralaje) en lugar de desde el centro de la Tierra.</summary>
    public bool IsTopocentric { get; private set; }

    public bool HasHouses { get; private set; }

    /// <summary>Válido solo si <see cref="HasHouses"/>.</summary>
    public HouseCusps Houses { get; private set; }

    /// <summary>
    /// True si el frame es un cielo progresado con ascendente y medio cielo propios (progresados por arco solar): no son
    /// casas de la carta (<see cref="HasHouses"/> sigue en false), solo dos puntos más que mostrar.
    /// </summary>
    public bool HasProgressedAngles { get; private set; }

    /// <summary>Válido solo si <see cref="HasProgressedAngles"/>.</summary>
    public double ProgressedAscendant { get; private set; }

    /// <summary>Válido solo si <see cref="HasProgressedAngles"/>.</summary>
    public double ProgressedMidheaven { get; private set; }

    public int AspectCount { get; private set; }

    /// <summary>Ordenados de menor a mayor orbe.</summary>
    public ReadOnlySpan<Aspect> Aspects => _aspects.AsSpan(0, AspectCount);

    public int FixedStarCount { get; private set; }

    /// <summary>Estrellas fijas de la carta (solo las copiadas con <see cref="CopyFrom"/>; el cielo en movimiento no las
    /// lleva).</summary>
    public ReadOnlySpan<FixedStarPosition> FixedStars => _stars.AsSpan(0, FixedStarCount);

    public int RoyalStarCount { get; private set; }

    /// <summary>Estrellas Reales de Persia de la carta (solo las copiadas con <see cref="CopyFrom"/>).</summary>
    public ReadOnlySpan<FixedStarPosition> RoyalStars => _royalStars.AsSpan(0, RoyalStarCount);

    /// <summary>
    /// Parte de la Fortuna con las casas propias del frame (diurna ASC + Luna − Sol; nocturna ASC + Sol − Luna). Sin
    /// asignaciones; falso si el frame no tiene casas, Sol o Luna.
    /// </summary>
    public bool TryGetFortune(out double longitude, out bool isDayChart)
    {
        if (HasHouses && TryGet(CelestialBody.Sun, out BodyPosition sun) && TryGet(CelestialBody.Moon, out BodyPosition moon))
        {
            isDayChart = ArabicParts.IsDayChart(sun.Longitude, Houses.Ascendant);
            longitude = ArabicParts.PartOfFortune(Houses.Ascendant, sun.Longitude, moon.Longitude);
            return true;
        }

        longitude = 0;
        isDayChart = false;
        return false;
    }

    /// <summary>
    /// Copia una carta calculada (acción puntual; no asigna). <paramref name="ayanamsaValue"/> es informativo
    /// (la carta ya viene en su zodiaco).
    /// </summary>
    public void CopyFrom(Chart chart, double ayanamsaValue = 0)
    {
        ArgumentNullException.ThrowIfNull(chart);
        JulianDayUt = chart.JulianDayUt;
        Zodiac = chart.Request.Zodiac;
        AyanamsaValue = chart.Request.Zodiac.IsSidereal ? ayanamsaValue : 0;
        Count = Math.Min(chart.Points.Length, _positions.Length);
        for (int i = 0; i < Count; i++)
        {
            _positions[i] = chart.Points[i].Position;
            _houseOfBody[i] = chart.Points[i].House;
        }

        HasProgressedAngles = false;
        HasEquatorial = false;
        SiderealTime = 0;
        IsTopocentric = chart.Request.Topocentric;
        HasHouses = chart.Houses.HasValue;
        Houses = chart.Houses.GetValueOrDefault();
        AspectCount = Math.Min(chart.Aspects.Length, _aspects.Length);
        chart.Aspects.AsSpan(0, AspectCount).CopyTo(_aspects);
        FixedStarCount = Math.Min(chart.FixedStars.Length, _stars.Length);
        chart.FixedStars.AsSpan(0, FixedStarCount).CopyTo(_stars);
        RoyalStarCount = Math.Min(chart.RoyalStars.Length, _royalStars.Length);
        chart.RoyalStars.AsSpan(0, RoyalStarCount).CopyTo(_royalStars);
    }

    /// <summary>
    /// Copia una carta fija como rueda exterior de una bi-rueda sobre <paramref name="natal"/> (p. ej. una revolución
    /// solar sobre la natal): sus posiciones, la casa natal en que cae cada una y sus aspectos sobre los cuerpos de la
    /// natal, como el cielo en movimiento de Tránsitos. El frame queda sin casas propias. No asigna.
    /// </summary>
    public void CopyOver(Chart chart, ChartFrame natal, double ayanamsaValue = 0)
    {
        ArgumentNullException.ThrowIfNull(natal);
        CopyFrom(chart, ayanamsaValue);
        HasHouses = false;
        Houses = default;
        FixedStarCount = 0;
        RoyalStarCount = 0;
        AssignHouses(natal.HasHouses, natal.Houses);
        ComputeAspectsTo(natal, chart.Request.AspectBodies, chart.Request.Aspects);
    }

    public bool TryGet(CelestialBody body, out BodyPosition position)
    {
        for (int i = 0; i < Count; i++)
        {
            if (_positions[i].Body == body)
            {
                position = _positions[i];
                return true;
            }
        }

        position = default;
        return false;
    }

    internal Span<BodyPosition> PositionBuffer => _positions;

    internal Span<double> RightAscensionBuffer => _rightAscensions;

    internal void SetCount(int count)
    {
        Count = count;
        HasProgressedAngles = false;
    }

    /// <summary>Ángulos progresados de <see cref="Progressions.SecondaryProgressions.TryApplyAngles"/>.</summary>
    internal void SetProgressedAngles(bool has, double ascendant, double midheaven)
    {
        HasProgressedAngles = has;
        ProgressedAscendant = ascendant;
        ProgressedMidheaven = midheaven;
    }

    internal void SetEquatorial(bool hasEquatorial, double siderealTime, bool topocentric)
    {
        IsTopocentric = topocentric;
        HasEquatorial = hasEquatorial;
        SiderealTime = siderealTime;
    }

    internal void SetHouses(bool hasHouses, in HouseCusps houses)
    {
        HasHouses = hasHouses;
        Houses = houses;
    }

    /// <summary>Asigna a cada posición la casa de <paramref name="reference"/> (sus propias casas o las natales).</summary>
    internal void AssignHouses(bool hasHouses, in HouseCusps reference)
    {
        for (int i = 0; i < Count; i++)
            _houseOfBody[i] = hasHouses ? reference.HouseOf(_positions[i].Longitude) : 0;
    }

    /// <summary>Aspectos entre los cuerpos de <paramref name="aspectBodies"/> de esta carta.</summary>
    internal void ComputeAspectsWithin(ReadOnlySpan<CelestialBody> aspectBodies,
        ReadOnlySpan<AspectDefinition> definitions)
    {
        int n = Select(aspectBodies, _aspectScratch);
        AspectCount = AspectCalculator.FindWithin(_aspectScratch.AsSpan(0, n), definitions, _aspects);
        SortByOrb(_aspects.AsSpan(0, AspectCount));
    }

    /// <summary>Aspectos de esta carta (en movimiento) sobre <paramref name="natal"/>.</summary>
    internal void ComputeAspectsTo(ChartFrame natal, ReadOnlySpan<CelestialBody> aspectBodies,
        ReadOnlySpan<AspectDefinition> definitions)
    {
        int n = Select(aspectBodies, _aspectScratch);
        int m = natal.Select(aspectBodies, natal._aspectScratch);
        AspectCount = AspectCalculator.FindBetween(_aspectScratch.AsSpan(0, n), natal._aspectScratch.AsSpan(0, m),
            definitions, _aspects);
        SortByOrb(_aspects.AsSpan(0, AspectCount));
    }

    private int Select(ReadOnlySpan<CelestialBody> bodies, Span<BodyPosition> destination)
    {
        int n = 0;
        foreach (CelestialBody body in bodies)
        {
            if (n < destination.Length && TryGet(body, out BodyPosition p))
                destination[n++] = p;
        }

        return n;
    }

    private static void SortByOrb(Span<Aspect> aspects)
    {
        // Inserción: n pequeño, estable y sin delegados.
        for (int i = 1; i < aspects.Length; i++)
        {
            Aspect current = aspects[i];
            int j = i - 1;
            while (j >= 0 && aspects[j].Orb > current.Orb)
            {
                aspects[j + 1] = aspects[j];
                j--;
            }

            aspects[j + 1] = current;
        }
    }
}
