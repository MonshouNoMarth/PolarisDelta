using System;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Progressions;
using PolarisDelta.Core.Returns;

namespace PolarisDelta.Core.Modules;

/// <summary>Personal: carta natal, tránsitos sobre ella y revoluciones solar y lunar.</summary>
public sealed class PersonalModule
{
    /// <summary>
    /// Estrellas fijas que se incluyen en la carta natal. Régulo y Antares están en el apartado de las Estrellas Reales
    /// (<see cref="ChartRequest.RoyalStars"/>), que la carta natal siempre lleva.
    /// </summary>
    public static readonly string[] DefaultFixedStars = ["Algol", "Spica"];

    /// <summary>Año trópico medio (días): de equinoccio a equinoccio.</summary>
    private const double TropicalYear = 365.24219;

    /// <summary>Año sidéreo medio (días): vuelta del Sol respecto a las estrellas.</summary>
    private const double SiderealYear = 365.25636;

    /// <summary>Mes trópico medio (días): vuelta de la Luna respecto al equinoccio.</summary>
    private const double TropicalMonth = 27.321582;

    /// <summary>Mes sidéreo medio (días): vuelta de la Luna respecto a las estrellas.</summary>
    private const double SiderealMonth = 27.321662;

    private readonly ChartCalculator _calculator;

    public PersonalModule(ChartCalculator calculator)
    {
        _calculator = calculator ?? throw new ArgumentNullException(nameof(calculator));
    }

    public Chart Natal(in BirthData birth, HouseSystem houseSystem, ZodiacSettings zodiac,
        AmbiguousTimePolicy? ambiguity = null) =>
        _calculator.Calculate(new ChartRequest(birth.ToUtc(ambiguity))
        {
            Zodiac = zodiac,
            Location = birth.Location,
            HouseSystem = houseSystem,
            FixedStars = DefaultFixedStars,
            RoyalStars = true,
        });

    /// <summary>Progresiones secundarias de <paramref name="natal"/> (día por año; ángulos por arco solar).</summary>
    public SecondaryProgressions Progressions(Chart natal) => new(_calculator, natal);

    /// <summary>
    /// Cielo en <paramref name="utc"/> referido a la carta natal: posiciones geocéntricas en el mismo zodiaco,
    /// casa natal en que cae cada tránsito, y aspectos tránsito→natal.
    /// </summary>
    public Transits Transits(Chart natal, DateTime utc)
    {
        ArgumentNullException.ThrowIfNull(natal);
        Chart sky = _calculator.Calculate(new ChartRequest(utc) { Zodiac = natal.Request.Zodiac });

        var placed = new ChartPoint[sky.Points.Length];
        for (int i = 0; i < placed.Length; i++)
        {
            BodyPosition p = sky.Points[i].Position;
            placed[i] = new ChartPoint(p, natal.Houses?.HouseOf(p.Longitude) ?? 0);
        }

        return new Transits(sky, placed, ChartCalculator.CrossAspects(sky, natal));
    }

    /// <summary>
    /// Revolución solar número <paramref name="age"/> (años cumplidos) de <paramref name="natal"/>: el Sol vuelve a su
    /// longitud natal en el zodiaco de la carta, así que en sideral el instante es el del retorno sideral (unos 20
    /// minutos más tarde por cada año de edad). Posiciones geocéntricas, como la natal.
    /// </summary>
    /// <param name="location">Lugar de la carta (relocalización); <c>null</c> = el lugar natal.</param>
    /// <param name="houseSystem">Sistema de casas; <c>null</c> = el de la natal.</param>
    /// <exception cref="ArgumentException">Edad negativa, natal sin Sol, o sin lugar ni sistema de casas.</exception>
    /// <exception cref="EphemerisException">El retorno cae fuera de las efemérides instaladas.</exception>
    public SolarReturn SolarReturn(Chart natal, int age, GeoLocation? location = null, HouseSystem? houseSystem = null)
    {
        ArgumentNullException.ThrowIfNull(natal);
        ArgumentOutOfRangeException.ThrowIfNegative(age);
        if (!natal.TryGet(CelestialBody.Sun, out ChartPoint sun))
            throw new ArgumentException("La carta natal no tiene Sol.", nameof(natal));
        if (natal.Request.Topocentric)
            throw new ArgumentException("La revolución solar se calcula sobre una natal geocéntrica.", nameof(natal));
        GeoLocation place = location ?? natal.Request.Location
            ?? throw new ArgumentException("La revolución solar necesita un lugar.", nameof(location));
        HouseSystem system = houseSystem ?? natal.Request.HouseSystem
            ?? throw new ArgumentException("La revolución solar necesita un sistema de casas.", nameof(houseSystem));

        ZodiacSettings zodiac = natal.Request.Zodiac;
        EphemerisService ephemeris = _calculator.Ephemeris;
        double year = zodiac.IsSidereal ? SiderealYear : TropicalYear;
        double jd = new ReturnSearch(ephemeris).Find(CelestialBody.Sun, sun.Position.Longitude, zodiac,
            natal.JulianDayUt + age * year, out double residual);

        return new SolarReturn(ReturnChart(natal, jd, place, system, out bool relocated), age, sun.Position.Longitude, residual, relocated);
    }

    /// <summary>
    /// Revolución lunar número <paramref name="index"/> de <paramref name="natal"/> (vueltas completas de la Luna desde el
    /// nacimiento; 0 = el nacimiento): la Luna vuelve a su longitud natal en el zodiaco de la carta. Posiciones geocéntricas.
    /// </summary>
    /// <param name="location">Lugar de la carta (relocalización); <c>null</c> = el lugar natal.</param>
    /// <param name="houseSystem">Sistema de casas; <c>null</c> = el de la natal.</param>
    /// <exception cref="ArgumentException">Número negativo, natal sin Luna, o sin lugar ni sistema de casas.</exception>
    /// <exception cref="EphemerisException">El retorno cae fuera de las efemérides instaladas.</exception>
    public LunarReturn LunarReturn(Chart natal, int index, GeoLocation? location = null, HouseSystem? houseSystem = null)
    {
        ArgumentNullException.ThrowIfNull(natal);
        ArgumentOutOfRangeException.ThrowIfNegative(index);
        if (!natal.TryGet(CelestialBody.Moon, out ChartPoint moon))
            throw new ArgumentException("La carta natal no tiene Luna.", nameof(natal));
        if (natal.Request.Topocentric)
            throw new ArgumentException("La revolución lunar se calcula sobre una natal geocéntrica.", nameof(natal));
        GeoLocation place = location ?? natal.Request.Location
            ?? throw new ArgumentException("La revolución lunar necesita un lugar.", nameof(location));
        HouseSystem system = houseSystem ?? natal.Request.HouseSystem
            ?? throw new ArgumentException("La revolución lunar necesita un sistema de casas.", nameof(houseSystem));

        // La Luna verdadera se aparta de la media menos de 8° (~0,6 días): el cruce más cercano al instante medio es el pedido.
        double jd = new ReturnSearch(_calculator.Ephemeris).Find(CelestialBody.Moon, moon.Position.Longitude,
            natal.Request.Zodiac, natal.JulianDayUt + index * LunarMonth(natal), out double residual);
        return new LunarReturn(ReturnChart(natal, jd, place, system, out bool relocated), index, moon.Position.Longitude, residual, relocated);
    }

    /// <summary>
    /// Número de la revolución lunar en curso en <paramref name="julianDayUt"/>: la última cuyo instante no es posterior
    /// (0 si el instante es anterior a la primera vuelta). Acción puntual: hasta tres búsquedas.
    /// </summary>
    public int LunarReturnIndexAt(Chart natal, double julianDayUt)
    {
        ArgumentNullException.ThrowIfNull(natal);
        if (!double.IsFinite(julianDayUt)) throw new ArgumentException("El instante debe ser un número finito.", nameof(julianDayUt));
        if (!natal.TryGet(CelestialBody.Moon, out ChartPoint moon))
            throw new ArgumentException("La carta natal no tiene Luna.", nameof(natal));
        double month = LunarMonth(natal);
        int index = (int)Math.Floor((julianDayUt - natal.JulianDayUt) / month);
        if (index <= 0) index = 1;
        var search = new ReturnSearch(_calculator.Ephemeris);
        // El cálculo medio puede fallar por una vuelta (la Luna va hasta 0,6 días adelantada o atrasada).
        for (int i = 0; i < 3 && index > 0; i++)
        {
            if (Instant(index) > julianDayUt) index--;
            else if (Instant(index + 1) <= julianDayUt) index++;
            else return index;
        }

        return Math.Max(index, 0);

        double Instant(int n) => search.Find(CelestialBody.Moon, moon.Position.Longitude, natal.Request.Zodiac,
            natal.JulianDayUt + n * month, out _);
    }

    private static double LunarMonth(Chart natal) => natal.Request.Zodiac.IsSidereal ? SiderealMonth : TropicalMonth;

    /// <summary>Carta de un retorno: el cielo del instante en el zodiaco y con los cuerpos y aspectos de la natal.</summary>
    private Chart ReturnChart(Chart natal, double jd, GeoLocation place, HouseSystem system, out bool relocated)
    {
        Chart chart = _calculator.Calculate(new ChartRequest(_calculator.Ephemeris.JulianDayUtToUtc(jd))
        {
            Zodiac = natal.Request.Zodiac,
            Location = place,
            HouseSystem = system,
            Bodies = natal.Request.Bodies,
            AspectBodies = natal.Request.AspectBodies,
            Aspects = natal.Request.Aspects,
        });
        relocated = natal.Request.Location is not GeoLocation birthplace ||
                    birthplace.Latitude != place.Latitude || birthplace.Longitude != place.Longitude ||
                    birthplace.AltitudeMeters != place.AltitudeMeters;
        return chart;
    }
}
