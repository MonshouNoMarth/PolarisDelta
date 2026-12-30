using System;
using System.Collections.Generic;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;

namespace PolarisDelta.Core.Modules;

/// <summary>
/// Construye cartas a partir de <see cref="EphemerisService"/>. Asigna memoria (arrays del resultado): usar en
/// acciones puntuales, no en bucles por frame.
/// </summary>
public sealed class ChartCalculator
{
    private readonly EphemerisService _ephemeris;

    public ChartCalculator(EphemerisService ephemeris)
    {
        _ephemeris = ephemeris ?? throw new ArgumentNullException(nameof(ephemeris));
    }

    public EphemerisService Ephemeris => _ephemeris;

    public Chart Calculate(ChartRequest request)
    {
        ArgumentNullException.ThrowIfNull(request);
        return Calculate(request, _ephemeris.UtcToJulianDayUt(request.Utc));
    }

    /// <summary>
    /// Carta en un día juliano UT dado, sin pasar por el calendario: <see cref="ChartRequest.Utc"/> solo queda como etiqueta.
    /// Para instantes calculados (día progresado), donde ir a UTC y volver puede mover hasta un segundo.
    /// </summary>
    internal Chart Calculate(ChartRequest request, double jd)
    {
        ArgumentNullException.ThrowIfNull(request);
        if (!double.IsFinite(jd))
            throw new ArgumentException("El día juliano debe ser un número finito.", nameof(jd));
        if (request.HouseSystem is not null && request.Location is null)
            throw new ArgumentException("Las casas requieren un lugar (Location).", nameof(request));
        if (request.Topocentric && request.Location is null)
            throw new ArgumentException("El cálculo topocéntrico requiere un lugar (Location).", nameof(request));

        var options = new CalculationOptions(request.Zodiac, request.Topocentric ? request.Location : null);

        HouseCusps? houses = null;
        if (request.HouseSystem is HouseSystem system && request.Location is GeoLocation location)
            houses = _ephemeris.CalculateHouses(jd, location, system, request.Zodiac);

        var unavailable = new List<string>();
        var points = new List<ChartPoint>(request.Bodies.Length);
        foreach (CelestialBody body in request.Bodies)
        {
            if (_ephemeris.TryCalculate(jd, body, options, out BodyPosition position, out string? error))
                points.Add(new ChartPoint(position, houses?.HouseOf(position.Longitude) ?? 0));
            else
                unavailable.Add(error!);
        }

        ChartPoint[] pointArray = points.ToArray();
        Aspect[] aspects = FindAspects(pointArray, request.AspectBodies, request.Aspects);

        double? fortune = null;
        bool? isDay = null;
        if (houses is HouseCusps h && TryFind(pointArray, CelestialBody.Sun, out BodyPosition sun)
            && TryFind(pointArray, CelestialBody.Moon, out BodyPosition moon))
        {
            isDay = ArabicParts.IsDayChart(sun.Longitude, h.Ascendant);
            fortune = ArabicParts.PartOfFortune(h.Ascendant, sun.Longitude, moon.Longitude);
        }

        var stars = new List<FixedStarPosition>(request.FixedStars.Length);
        foreach (string star in request.FixedStars)
        {
            if (_ephemeris.TryCalculateFixedStar(jd, star, request.Zodiac, out FixedStarPosition s, out string? error))
                stars.Add(s);
            else
                unavailable.Add(error!);
        }

        var royal = new List<FixedStarPosition>(request.RoyalStars ? Stars.RoyalStars.Count : 0);
        if (request.RoyalStars)
        {
            foreach (string star in Stars.RoyalStars.Names)
            {
                if (_ephemeris.TryCalculateFixedStar(jd, star, request.Zodiac, out FixedStarPosition s, out string? error))
                    royal.Add(s);
                else
                    unavailable.Add(error!);
            }
        }

        return new Chart(request, jd, pointArray, houses, aspects, fortune, isDay, stars.ToArray(), royal.ToArray(),
            unavailable.ToArray());
    }

    /// <summary>Aspectos de los cuerpos de <paramref name="moving"/> sobre los de <paramref name="natal"/>.</summary>
    public static Aspect[] CrossAspects(Chart moving, Chart natal, AspectDefinition[]? definitions = null)
    {
        ArgumentNullException.ThrowIfNull(moving);
        ArgumentNullException.ThrowIfNull(natal);
        definitions ??= AspectDefinition.Major;
        BodyPosition[] a = Select(moving.Points, moving.Request.AspectBodies);
        BodyPosition[] b = Select(natal.Points, natal.Request.AspectBodies);
        var buffer = new Aspect[a.Length * b.Length];
        int n = AspectCalculator.FindBetween(a, b, definitions, buffer);
        return SortByOrb(buffer, n);
    }

    private static Aspect[] FindAspects(ChartPoint[] points, CelestialBody[] aspectBodies,
        AspectDefinition[] definitions)
    {
        BodyPosition[] selected = Select(points, aspectBodies);
        var buffer = new Aspect[selected.Length * (selected.Length - 1) / 2 + 1];
        int n = AspectCalculator.FindWithin(selected, definitions, buffer);
        return SortByOrb(buffer, n);
    }

    private static Aspect[] SortByOrb(Aspect[] buffer, int count)
    {
        var result = new Aspect[count];
        Array.Copy(buffer, result, count);
        Array.Sort(result, static (x, y) => x.Orb.CompareTo(y.Orb));
        return result;
    }

    private static BodyPosition[] Select(ChartPoint[] points, CelestialBody[] bodies)
    {
        var result = new List<BodyPosition>(bodies.Length);
        foreach (CelestialBody body in bodies)
        {
            if (TryFind(points, body, out BodyPosition position))
                result.Add(position);
        }

        return result.ToArray();
    }

    /// <summary>Busca la posición de <paramref name="body"/> entre los puntos de una carta (búsqueda lineal).</summary>
    internal static bool TryFind(ReadOnlySpan<ChartPoint> points, CelestialBody body, out BodyPosition position)
    {
        foreach (ChartPoint p in points)
        {
            if (p.Position.Body == body)
            {
                position = p.Position;
                return true;
            }
        }

        position = default;
        return false;
    }
}
