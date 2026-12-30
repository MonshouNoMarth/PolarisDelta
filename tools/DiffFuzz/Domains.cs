using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using PolarisDelta.Core.Astro;
using PolarisDelta.Core.AstroMap;
using PolarisDelta.Core.Cycles;
using PolarisDelta.Core.Eclipses;
using PolarisDelta.Core.Ephemeris;
using PolarisDelta.Core.Modules;
using PolarisDelta.Core.Progressions;
using PolarisDelta.Core.Returns;
using PolarisDelta.Core.Stars;
using PolarisDelta.Core.Timeline;

namespace PolarisDelta.DiffFuzz;

/// <summary>Generadores de casos aleatorios, uno por función de la aplicación.</summary>
internal sealed class Domains(EphemerisService eph, Random rnd, Report report, string ephe)
{
    private const double Start = 2159716.5 + 10; // 1201-01-01
    private const double End = 2597641.5 - 370;  // 2399
    private const double Switch = 2378496.5;     // 1800-01-01: cambio de fichero

    private static readonly CelestialBody[] Bodies = Enum.GetValues<CelestialBody>();
    private static readonly CelestialBody[] Planets = CelestialBodies.Planets;
    private static readonly HouseSystem[] Systems = Enum.GetValues<HouseSystem>();
    private static readonly Ayanamsa[] Ayanamsas = Enum.GetValues<Ayanamsa>();

    private static readonly Metric Lon = new("longitud", 1);
    // Holgura para la Lilith osculadora y para el salto de 0,63" de Plutón entre sepl_12 y sepl_18 (igual en C).
    private static readonly Metric Interpolated = new("longitud", 3);
    private static readonly Metric Lat = new("latitud", 1, false);
    private static readonly Metric Dec = new("declinación", 1, false);

    public List<Case> Generate(double scale, string[]? only)
    {
        var cases = new List<Case>();
        void Add(string name, int n, Func<IEnumerable<Case>> make)
        {
            if (only is not null && !only.Contains(name)) return;
            n = Math.Max(1, (int)(n * scale));
            for (int i = 0; i < n; i++) cases.AddRange(make());
        }

        Add("posiciones", 40000, () => [Position()]);
        Add("casas", 30000, () => [Houses()]);
        Add("ayanamsa", 5000, () => [AyanamsaValue()]);
        Add("tiempo sidéreo", 5000, () => [Sidereal()]);
        Add("UTC a JD", 10000, () => [Utc()]);
        Add("calendario", 20000, Calendar);
        Add("estrellas", 4000, () => [Star()]);
        Add("aspectos", 40000, () => [AspectPair()]);
        Add("carta completa", 1500, FullChart);
        Add("espacio local", 5000, () => [LocalSpaceCase()]);
        Add("astrocartografía", 5000, () => [Horizon()]);
        Add("eclipses", 400, () => [EclipseCase()]);
        Add("trayectoria de eclipse", 12, PathCases);
        Add("ciclos", 60, () => [Cycle()]);
        Add("precálculo", 60, TimelineCases);
        Add("revoluciones", 3000, () => [rnd.Next(4) switch { 0 => LunarCrossing(), 1 => LunarReturnCase(), _ => SolarReturnCase() }]);
        Add("progresiones", 3000, () => [ProgressionCase()]);
        return cases;
    }

    // ---- Entradas aleatorias ----

    private static string S(double v) => v.ToString("R", CultureInfo.InvariantCulture);
    private static string Tag(int sid, double jd = 0) =>
        (sid < 0 ? "tropical" : ((Ayanamsa)sid).ToString()) + (Math.Abs(jd - Switch) < 5 ? " (borde de 1800)" : "");
    private double Range(double a, double b) => a + rnd.NextDouble() * (b - a);
    private T Pick<T>(T[] items) => items[rnd.Next(items.Length)];

    /// <summary>Uniforme en 1201–2399, con un 5 % pegado al cambio de fichero de 1800.</summary>
    private double Jd() => rnd.Next(20) switch
    {
        0 => Switch + Range(-3, 3) * Math.Pow(10, -rnd.Next(5)),
        1 or 2 or 3 or 4 or 5 => Range(2415020.5, 2470000.5), // 1900–2050: el uso normal
        _ => Range(Start, End),
    };

    private int Sid() => rnd.Next(5) < 2 ? -1 : rnd.Next(10) == 0 ? (int)Ayanamsa.J2000 : (int)Pick(Ayanamsas);

    private static ZodiacSettings Zodiac(int sid) =>
        sid < 0 ? ZodiacSettings.Tropical : ZodiacSettings.Sidereal((Ayanamsa)sid);

    private GeoLocation Place()
    {
        double lat = rnd.Next(12) switch
        {
            0 => Range(-90, 90),
            1 => Pick([0.0, 90, -90, 66.5, -66.5, 23.44, 66.56, 89.999]),
            _ => Range(-65, 65),
        };
        double lon = rnd.Next(15) == 0 ? Pick([0.0, 180, -180, 90]) : Range(-180, 180);
        return new GeoLocation(lat, lon, rnd.Next(3) == 0 ? Range(-400, 8800) : 0);
    }

    // ---- Efemérides ----

    private static int Ipl(CelestialBody b) => b switch
    {
        // Numeración de Swiss Ephemeris escrita aparte de SweCodes (es parte de lo que se comprueba).
        CelestialBody.MeanNode => 10, CelestialBody.TrueNode => 11, CelestialBody.MeanLilith => 12,
        CelestialBody.TrueLilith => 13, CelestialBody.Eris => 146199,
        _ => (int)b,
    };

    private Case Position()
    {
        double jd = Jd();
        CelestialBody body = Pick(Bodies);
        int sid = Sid();
        GeoLocation? topo = rnd.Next(5) < 2 ? Place() : null;
        GeoLocation p = topo.GetValueOrDefault();
        var options = new CalculationOptions(Zodiac(sid), topo);
        return new Case
        {
            Early = jd < Switch, Domain = "posiciones",
            Label = $"{body}{(topo is null ? "" : " topocéntrico")} {Tag(sid, jd)}",
            Query = $"P {S(jd)} {Ipl(body)} {sid} {(topo is null ? 0 : 1)} {S(p.Latitude)} {S(p.Longitude)} {S(p.AltitudeMeters)}",
            App = () =>
            {
                BodyPosition r = eph.Calculate(jd, body, options);
                return [r.Longitude, r.Latitude, r.DistanceAu, r.LongitudeSpeed, 0, r.Declination];
            },
            Metrics =
            [
                Lon, Lat, new("distancia", 1e-6, false, 1, " ua"),
                // A menos de 0,1 días del cambio de fichero de 1800 la velocidad topocéntrica de C salta 77"/d (deriva entre dos
                // ficheros): no sirve de referencia.
                topo is not null && Math.Abs(jd - Switch) < 0.1 ? new("(sin comparar)", double.PositiveInfinity)
                    : body == CelestialBody.TrueLilith ? new("velocidad (Lilith osculadora)", 60, false, 3600, "\"/d") : new("velocidad", 1, false, 3600, "\"/d"),
                new("(sin comparar)", double.PositiveInfinity), Dec,
            ],
        };
    }

    private Case Houses()
    {
        double jd = Jd();
        GeoLocation p = Place();
        HouseSystem system = Pick(Systems);
        int sid = Sid();
        ZodiacSettings z = Zodiac(sid);
        string letter = system switch
        {
            HouseSystem.Placidus => "P", HouseSystem.Koch => "K", HouseSystem.WholeSign => "W", HouseSystem.Equal => "E",
            HouseSystem.Regiomontanus => "R", HouseSystem.Campanus => "C", HouseSystem.Porphyry => "O",
            HouseSystem.Topocentric => "T", HouseSystem.Alcabitius => "B", _ => "M",
        };
        var metrics = Enumerable.Repeat(new Metric("cúspides", 1), 12)
            .Concat([new("ASC", 1), new("MC", 1), new("ARMC", 1), new("vértice", 1)]).ToArray();
        return new Case
        {
            Early = jd < Switch, Domain = "casas",
            Label = $"{system} {Tag(sid, jd)}{(Math.Abs(p.Latitude) > 66 ? " (polar)" : "")}",
            Query = $"H {S(jd)} {sid} {S(p.Latitude)} {S(p.Longitude)} @{letter}",
            App = () =>
            {
                HouseCusps h = eph.CalculateHouses(jd, p, system, z);
                return Enumerable.Range(1, 12).Select(i => h[i]).Concat([h.Ascendant, h.Midheaven, h.Armc, h.Vertex]).ToArray();
            },
            Metrics = metrics,
        };
    }

    private Case AyanamsaValue()
    {
        double jd = Jd();
        Ayanamsa a = Pick(Ayanamsas);
        return new Case
        {
            Early = jd < Switch, Domain = "ayanamsa", Label = a.ToString(), Query = $"A {S(jd)} {(int)a}",
            App = () => [eph.GetAyanamsa(jd, a)], Metrics = [new(a.ToString(), 1)],
        };
    }

    private Case Sidereal()
    {
        double jd = Jd();
        return new Case
        {
            Domain = "tiempo sidéreo", Query = $"T {S(jd)}", App = () => [eph.SiderealTime(jd)], Metrics = [new("ángulo", 1)],
        };
    }

    // ---- Revoluciones ----

    // El instante amplifica cualquier diferencia de longitud: 24 s por segundo de arco en el Sol y 1,8 s en la Luna. La Luna
    // de SwissEphNet se aparta de la de C hasta ~0,004" (ruido numérico de la lectura de los .se1), es decir, ~8 ms.
    private static readonly Metric ReturnInstant = new("instante", 0.02, false, 86400, " s");

    /// <summary>Revolución solar completa (<see cref="PersonalModule.SolarReturn"/>) frente a <c>swe_solcross_ut</c>.</summary>
    private Case SolarReturnCase()
    {
        int age = rnd.Next(4) == 0 ? rnd.Next(0, 3) : rnd.Next(0, 121);
        DateTime birth = Instant(1201, 2398 - age);
        int sid = Sid();
        GeoLocation place = Place(), other = Place();
        bool relocated = rnd.Next(2) == 0;
        GeoLocation where = relocated ? other : place;
        var calc = new ChartCalculator(eph);
        var personal = new PersonalModule(calc);
        Chart natal = calc.Calculate(new ChartRequest(birth) { Zodiac = Zodiac(sid), Location = place, HouseSystem = HouseSystem.Equal });
        natal.TryGet(CelestialBody.Sun, out ChartPoint sun);
        double year = sid < 0 ? 365.24219 : 365.25636;
        double near = natal.JulianDayUt + age * year;
        return new Case
        {
            Early = near < Switch, Domain = "revoluciones",
            Label = $"solar, edad {age}{(relocated ? " relocalizada" : "")} {Tag(sid, near)}",
            Query = $"R 0 {S(sun.Position.Longitude)} {sid} {S(near - 100)} {S(where.Latitude)} {S(where.Longitude)}",
            App = () =>
            {
                SolarReturn r = personal.SolarReturn(natal, age, relocated ? other : null);
                r.Chart.TryGet(CelestialBody.Sun, out ChartPoint p);
                HouseCusps h = r.Chart.Houses!.Value;
                return [r.JulianDayUt, p.Position.Longitude, h.Ascendant, h.Midheaven];
            },
            Metrics = [ReturnInstant, Lon, Angle(where, "ASC"), new("MC", 1)],
        };
    }

    /// <summary>Revolución lunar completa (<see cref="PersonalModule.LunarReturn"/> y la revolución en curso) frente a
    /// <c>swe_mooncross_ut</c>.</summary>
    private Case LunarReturnCase()
    {
        // Hasta 1 500 vueltas (112 años); una de cada cuatro, en las tres primeras.
        int index = rnd.Next(4) == 0 ? rnd.Next(0, 4) : rnd.Next(0, 1501);
        DateTime birth = Instant(1201, 2398 - index / 13 - 1);
        int sid = Sid();
        GeoLocation place = Place(), other = Place();
        bool relocated = rnd.Next(2) == 0;
        GeoLocation where = relocated ? other : place;
        var calc = new ChartCalculator(eph);
        var personal = new PersonalModule(calc);
        Chart natal = calc.Calculate(new ChartRequest(birth) { Zodiac = Zodiac(sid), Location = place, HouseSystem = HouseSystem.Equal });
        natal.TryGet(CelestialBody.Moon, out ChartPoint moon);
        double near = natal.JulianDayUt + index * (sid < 0 ? 27.321582 : 27.321662);
        double probe = Range(0.01, 26.5);
        return new Case
        {
            Early = near < Switch, Domain = "revoluciones",
            Label = $"lunar completa, n.º {index}{(relocated ? " relocalizada" : "")} {Tag(sid, near)}",
            // La Luna verdadera se aparta de la media menos de 1,3 días entre dos cartas: el primer paso tras «near − 10» es el pedido.
            Query = $"R 1 {S(moon.Position.Longitude)} {sid} {S(near - 10)} {S(where.Latitude)} {S(where.Longitude)}",
            App = () =>
            {
                LunarReturn r = personal.LunarReturn(natal, index, relocated ? other : null);
                r.Chart.TryGet(CelestialBody.Moon, out ChartPoint p);
                HouseCusps h = r.Chart.Houses!.Value;
                // La revolución en curso un rato después de esta es esta misma; si no, el instante sale NaN y el caso falla.
                int current = personal.LunarReturnIndexAt(natal, r.JulianDayUt + probe);
                return [current == index ? r.JulianDayUt : double.NaN, p.Position.Longitude, h.Ascendant, h.Midheaven];
            },
            Metrics = [ReturnInstant, Lon, Angle(where, "ASC"), new("MC", 1)],
        };
    }

    /// <summary>Progresión secundaria (<see cref="SecondaryProgressions.Calculate"/>) frente a <c>swe_calc_ut</c> en el día
    /// progresado y <c>swe_houses_armc</c> desde el MC natal más el arco solar.</summary>
    private Case ProgressionCase()
    {
        DateTime birth = Instant(1201, 2270);
        int sid = Sid();
        GeoLocation place = Place();
        HouseSystem system = Pick(Systems);
        // Plácido y Koch no existen dentro del círculo polar (la aplicación lo dice en vez de dar otras casas).
        while (system is HouseSystem.Placidus or HouseSystem.Koch && Math.Abs(place.Latitude) > 66) place = Place();
        string letter = system switch
        {
            HouseSystem.Placidus => "P", HouseSystem.Koch => "K", HouseSystem.WholeSign => "W", HouseSystem.Equal => "E",
            HouseSystem.Regiomontanus => "R", HouseSystem.Campanus => "C", HouseSystem.Porphyry => "O",
            HouseSystem.Topocentric => "T", HouseSystem.Alcabitius => "B", _ => "M",
        };
        var calc = new ChartCalculator(eph);
        Chart natal = calc.Calculate(new ChartRequest(birth) { Zodiac = Zodiac(sid), Location = place, HouseSystem = system });
        // Edades de −2 a 125 años; una de cada cuatro, en los tres primeros.
        double target = natal.JulianDayUt + (rnd.Next(4) == 0 ? Range(0, 3) : Range(-2, 125)) * SecondaryProgressions.TropicalYear;
        var progressions = new SecondaryProgressions(calc, natal);
        Metric cusp = new("cúspides", 1);
        return new Case
        {
            Early = natal.JulianDayUt < Switch, Domain = "progresiones",
            Label = $"{system} {Tag(sid, natal.JulianDayUt)}{(Math.Abs(place.Latitude) > 66 ? " (polar)" : "")}",
            Query = $"S {S(natal.JulianDayUt)} {S(target)} {sid} {S(place.Latitude)} {S(place.Longitude)} @{letter}",
            App = () =>
            {
                ProgressedChart p = progressions.Calculate(target);
                p.Chart.TryGet(CelestialBody.Sun, out ChartPoint sun);
                p.Chart.TryGet(CelestialBody.Moon, out ChartPoint moon);
                return new[] { p.ProgressedJulianDayUt, sun.Position.Longitude, moon.Position.Longitude, p.Houses.Ascendant, p.Houses.Midheaven }
                    .Concat(Enumerable.Range(1, 12).Select(i => p.Houses[i])).ToArray();
            },
            Metrics = new Metric[] { new("día progresado", 1e-4, false, 86400, " s"), Lon, Lon, new("ASC", 1), new("MC", 1) }
                .Concat(Enumerable.Repeat(cusp, 12)).ToArray(),
        };
    }

    /// <summary>Paso de la Luna por una longitud (<see cref="ReturnSearch"/>) frente a <c>swe_mooncross_ut</c>.</summary>
    private Case LunarCrossing()
    {
        double jd0 = Range(Start, End - 16000);
        int sid = Sid();
        double target = eph.Calculate(jd0, CelestialBody.Moon, CalculationOptions.Geocentric(Zodiac(sid))).Longitude;
        // Mes sidéreo medio; la Luna verdadera se aparta de la media hasta ~0,6 días.
        double near = jd0 + rnd.Next(0, 550) * 27.321582 + Range(-3, 3);
        GeoLocation where = Place();
        var search = new ReturnSearch(eph);
        var calc = new ChartCalculator(eph);
        return new Case
        {
            Early = near < Switch, Domain = "revoluciones", Label = "lunar " + Tag(sid, near),
            Query = $"R 1 {S(target)} {sid} {S(near - 10)} {S(where.Latitude)} {S(where.Longitude)}",
            App = () =>
            {
                double t = search.Find(CelestialBody.Moon, target, Zodiac(sid), near, out _);
                Chart chart = calc.Calculate(new ChartRequest(eph.JulianDayUtToUtc(t))
                {
                    Zodiac = Zodiac(sid), Location = where, HouseSystem = HouseSystem.Equal,
                });
                chart.TryGet(CelestialBody.Moon, out ChartPoint p);
                HouseCusps h = chart.Houses!.Value;
                return [t, p.Position.Longitude, h.Ascendant, h.Midheaven];
            },
            Metrics = [ReturnInstant, Lon, Angle(where, "ASC"), new("MC", 1)],
        };
    }

    /// <summary>
    /// Cerca de los círculos polares y dentro de ellos el ASC puede girar sin límite (miles de ″/s cuando la eclíptica roza el horizonte) y los
    /// milisegundos que separan los dos instantes de una revolución lunar ya lo mueven: allí no se compara (lo cubre «casas»).
    /// </summary>
    private static Metric Angle(GeoLocation where, string name) =>
        Math.Abs(where.Latitude) > 60 ? new("(sin comparar)", double.PositiveInfinity) : new(name, 1);

    private DateTime Instant(int from = 1201, int to = 2399) =>
        new DateTime(from, 1, 1, 0, 0, 0, DateTimeKind.Utc).AddTicks((long)(rnd.NextDouble() * (new DateTime(to, 1, 1) - new DateTime(from, 1, 1)).Ticks));

    private static string U(DateTime t) =>
        $"U {t.Year} {t.Month} {t.Day} {t.Hour} {t.Minute} {S(t.Second + t.Ticks % 10000000 / 1e7)}";

    private Case Utc()
    {
        DateTime t = rnd.Next(2) == 0 ? Instant() : Instant(1960, 2040);
        return new Case
        {
            Domain = "UTC a JD", Query = U(t), App = () => [eph.UtcToJulianDayUt(t)],
            Metrics = [new("UT1", t.Year is >= 1972 and < 2028 ? 0.05 : 1, false, 86400, " s")],
        };
    }

    private IEnumerable<Case> Calendar()
    {
        int y = rnd.Next(1, 3000), m = rnd.Next(1, 13), d = rnd.Next(1, DateTime.DaysInMonth(y, m) + 1);
        double h = rnd.Next(4) == 0 ? rnd.Next(24) : Range(0, 24);
        yield return new Case
        {
            Domain = "calendario", Query = $"J {y} {m} {d} {S(h)}",
            App = () => [JulianDate.ToJulianDay(y, m, d, h), JulianDate.ToJulianDayFromJulianCalendar(y, m, d, h)],
            Metrics = [new("gregoriano a JD", 1e-4, false, 86400, " s"), new("juliano a JD", 1e-4, false, 86400, " s")],
        };
        double jd = rnd.Next(4) == 0 ? Math.Round(Range(2159716.5, End)) + 0.5 - Range(0, 1) / 86400 : Range(2159716.5, End);
        JulianDate.FromJulianDay(jd, out int ay, out int am, out int ad, out int ah, out int ami, out int asec);
        yield return new Case
        {
            Domain = "calendario", Query = $"G {S(jd)}",
            Check = e =>
            {
                var app = new DateTime(ay, am, ad, ah, ami, asec);
                DateTime expected = new DateTime((int)e![0], (int)e[1], (int)e[2]).AddSeconds(e[3]);
                double diff = Math.Abs((app - expected).TotalSeconds);
                report.Measure("calendario", new Metric("JD a fecha", 0.501, false, 1, " s"), diff, $"JD {S(jd)}");
                return null;
            },
        };
    }

    private KeyValuePair<string, int>[]? _stars;

    /// <summary>Designación → número de registro, que es como la vista Estrellas recorre el catálogo.</summary>
    private KeyValuePair<string, int>[] Stars()
    {
        // Una designación con dos registros distintos (VC) es ambigua también en Swiss Ephemeris: no sirve de comparación.
        var map = new Dictionary<string, int>();
        FixedStarCatalog catalog = FixedStarCatalog.Load(Path.Combine(ephe, "sefstars.txt"));
        for (int n = 1; n <= catalog.RecordCount; n++)
        {
            if (!eph.TryCalculateFixedStar(2451545, n.ToString(CultureInfo.InvariantCulture), ZodiacSettings.Tropical, out FixedStarPosition p, out _)) break;
            map.TryAdd(p.Name[(p.Name.IndexOf(',') + 1)..].Trim(), n);
        }

        map.Remove("VC");
        return map.ToArray();
    }

    private Case Star()
    {
        _stars ??= Stars();
        KeyValuePair<string, int> e;
        do e = Pick(_stars); while (e.Key.Contains(' '));
        // Las estrellas de la carta natal se piden por su nombre tradicional.
        (string Name, string Key)[] named = [("Algol", "bePer"), ("Spica", "alVir"), ("Aldebaran", "alTau"), ("Regulus", "alLeo"), ("Antares", "alSco"), ("Fomalhaut", "alPsA")];
        string? byName = null;
        if (rnd.Next(3) == 0)
        {
            (byName, string key) = Pick(named);
            e = new(key, 0);
        }

        double jd = Jd();
        int sid = Sid();
        ZodiacSettings z = Zodiac(sid);
        string record = byName ?? e.Value.ToString(CultureInfo.InvariantCulture);
        return new Case
        {
            Early = jd < Switch, Domain = "estrellas", Label = Tag(sid, jd), Query = $"F {S(jd)} {sid} @,{e.Key}",
            App = () => eph.TryCalculateFixedStar(jd, record, z, out FixedStarPosition p, out string? error)
                ? [p.Longitude, p.Latitude, p.Declination]
                : throw new EphemerisException(error!),
            Metrics = [Lon, Lat, Dec],
        };
    }

    // ---- Aspectos ----

    /// <summary>Aspecto esperado a partir de la separación del oráculo: menor orbe dentro del máximo; aplicativo si decrece.</summary>
    private static string? CheckAspect(double[] e, bool found, in Aspect a)
    {
        (AspectType T, double Angle, double Orb)[] table =
        [
            (AspectType.Conjunction, 0, 8), (AspectType.Opposition, 180, 8), (AspectType.Square, 90, 7),
            (AspectType.Trine, 120, 7), (AspectType.Sextile, 60, 5),
        ];
        double sep = e[0];
        var inside = table.Where(x => Math.Abs(sep - x.Angle) <= x.Orb).ToArray();
        bool edge = table.Any(x => Math.Abs(Math.Abs(sep - x.Angle) - x.Orb) < 1e-9);
        if (edge) return null;
        if (found != (inside.Length > 0)) return $"aspecto {(found ? "de más" : "perdido")}: separación {S(sep)}";
        if (!found) return null;
        (AspectType t, double angle, _) = inside.MinBy(x => Math.Abs(sep - x.Angle));
        if (a.Type != t) return $"{a.Type} en vez de {t}";
        double orb = sep - angle;
        if (Math.Abs(a.Orb - Math.Abs(orb)) > 1e-9) return $"orbe {S(a.Orb)} en vez de {S(Math.Abs(orb))}";
        // Cerca del orbe 0 o de velocidad 0 la diferencia finita no decide.
        if (Math.Abs(orb) < 1e-2 || Math.Abs(e[1]) < 1e-6) return null;
        bool applying = orb * e[1] < 0;
        return a.IsApplying == applying ? null : $"fase {(a.IsApplying ? "aplicativa" : "separativa")} al revés";
    }

    private Case AspectPair()
    {
        double la = Range(0, 360), va = Range(-1.5, 14), vb = Range(-1.5, 14);
        double lb = rnd.Next(3) == 0 ? Range(0, 360) : AngleMath.Normalize360(la + Pick([0.0, 60, 90, 120, 180, 240, 270, 300]) + Range(-9, 9));
        var a = new BodyPosition(CelestialBody.Sun, la, 0, 1, va, 0);
        var b = new BodyPosition(CelestialBody.Moon, lb, 0, 1, vb, 0);
        bool found = AspectCalculator.TryFind(a, b, AspectDefinition.Major, out Aspect aspect);
        return new Case
        {
            Domain = "aspectos", Query = $"Q {S(la)} {S(va)} {S(lb)} {S(vb)}", Check = e => CheckAspect(e!, found, aspect),
        };
    }

    // ---- Carta completa: lo que ve el usuario, de la fecha civil a la tabla ----

    private IEnumerable<Case> FullChart()
    {
        DateTime utc = rnd.Next(2) == 0 ? Instant() : Instant(1900, 2050);
        GeoLocation place = new(Range(-64, 64), Range(-180, 180), 0);
        HouseSystem system = Pick(Systems);
        int sid = Sid();
        bool city = rnd.Next(2) == 0;
        var module = new PlaceModule(new ChartCalculator(eph));
        Chart chart = city ? module.City(utc, place, system, Zodiac(sid)) : module.Country(utc, place, system, Zodiac(sid));
        if (chart.Unavailable.Length > 0 || chart.Points.Length != Bodies.Length)
            report.Fail("carta completa", $"cuerpos no disponibles: {string.Join("; ", chart.Unavailable)}");
        double jd = chart.JulianDayUt;
        yield return new Case
        {
            Domain = "carta completa", Query = U(utc), App = () => [jd], Metrics = [new("instante", 1, false, 86400, " s")],
        };
        foreach (ChartPoint p in chart.Points)
        {
            BodyPosition q = p.Position;
            yield return new Case
            {
                Domain = "carta completa", Label = $"{q.Body} {Tag(sid, jd)}",
                Query = $"P {S(jd)} {Ipl(q.Body)} {sid} {(city ? 1 : 0)} {S(place.Latitude)} {S(place.Longitude)} 0",
                App = () => [q.Longitude, q.Latitude], Metrics = [Lon, Lat],
            };
        }

        // Casa de cada cuerpo y Fortuna, a partir de las cúspides del oráculo.
        string letter = system switch
        {
            HouseSystem.Placidus => "P", HouseSystem.Koch => "K", HouseSystem.WholeSign => "W", HouseSystem.Equal => "E",
            HouseSystem.Regiomontanus => "R", HouseSystem.Campanus => "C", HouseSystem.Porphyry => "O",
            HouseSystem.Topocentric => "T", HouseSystem.Alcabitius => "B", _ => "M",
        };
        yield return new Case
        {
            Domain = "carta completa", Label = $"casas {system}",
            Query = $"H {S(jd)} {sid} {S(place.Latitude)} {S(place.Longitude)} @{letter}",
            Check = e =>
            {
                foreach (ChartPoint p in chart.Points)
                {
                    double lon = p.Position.Longitude;
                    // El cuerpo está en la casa cuya cúspide queda más cerca por detrás.
                    int expected = Enumerable.Range(0, 12).MinBy(i => ((lon - e![i]) % 360 + 360) % 360) + 1;
                    double near = Enumerable.Range(0, 12).Min(i => Math.Abs(AngleMath.Normalize180(lon - e![i])));
                    if (p.House != expected && near > 1 / 3600.0) return $"{p.Position.Body} en casa {p.House} en vez de {expected}";
                }

                chart.TryGet(CelestialBody.Sun, out ChartPoint sun);
                chart.TryGet(CelestialBody.Moon, out ChartPoint moon);
                double s = sun.Position.Longitude, m = moon.Position.Longitude, asc = e![12];
                double above = Math.Sin((s - asc) * Math.PI / 180); // < 0: por encima del horizonte
                if (Math.Abs(above) < 1e-5) return null;
                double fortune = above < 0 ? asc + m - s : asc + s - m;
                double error = Math.Abs(AngleMath.Normalize180(chart.PartOfFortune!.Value - fortune)) * 3600;
                report.Measure("carta completa", new Metric("Fortuna", 1), error, U(utc));
                return chart.IsDayChart == above < 0 ? null : "carta diurna/nocturna al revés";
            },
        };
    }

    // ---- Mapa ----

    private BodyPosition Equatorial(double jd, CelestialBody body, out double ra)
    {
        var timeline = new SkyTimeline(eph, new SkyTimelineOptions { Bodies = [body], AspectBodies = [], HalfSpanDays = 3 });
        timeline.Build(jd);
        var frame = new ChartFrame();
        timeline.TryEvaluate(jd, ZodiacMode.Tropical, frame);
        ra = frame.RightAscensions[0];
        return frame.Positions[0];
    }

    private Case LocalSpaceCase()
    {
        double jd = Range(Start, End);
        CelestialBody body = Pick(Planets);
        double lat = Range(-85, 85), lon = Range(-180, 180);
        return new Case
        {
            Domain = "espacio local", Label = body.ToString(), Query = $"Z {S(jd)} {Ipl(body)} {S(lat)} {S(lon)}",
            App = () =>
            {
                BodyPosition p = Equatorial(jd, body, out double ra);
                double az = LocalSpace.Azimuth(ra, p.Declination, eph.SiderealTime(jd), lat, lon, out double alt);
                // El acimut degenera en el cenit: se compara el desplazamiento sobre el cielo.
                return [az, alt];
            },
            Metrics = [new("acimut", 60), new("altura", 2, false)],
        };
    }

    private Case Horizon()
    {
        double jd = Range(Start, End);
        CelestialBody body = Pick(Planets);
        double lat = Range(-66, 66);
        bool rising = rnd.Next(2) == 0;
        BodyPosition p = Equatorial(jd, body, out double ra);
        double theta = eph.SiderealTime(jd);
        if (!AstroCartography.TryHorizonLongitude(ra, p.Declination, theta, lat, rising, out double lon))
        {
            // Circumpolar: en el oráculo la altura no cambia de signo; se comprueba en la culminación más cercana a 0.
            double mc = p.Declination * lat > 0
                ? AstroCartography.ImumCoeliLongitude(ra, theta) : AstroCartography.MidheavenLongitude(ra, theta);
            return new Case
            {
                Domain = "astrocartografía", Query = $"Z {S(jd)} {Ipl(body)} {S(lat)} {S(mc)}",
                Check = e => p.Declination * lat > 0 == e![1] > -1e-3 ? null : $"no es circumpolar (altura {S(e[1])})",
            };
        }

        return new Case
        {
            Domain = "astrocartografía", Label = $"{body} {(rising ? "AC" : "DC")}", Query = $"Z {S(jd)} {Ipl(body)} {S(lat)} {S(lon)}",
            Check = e =>
            {
                report.Measure("astrocartografía", new Metric("altura en la línea AC/DC", 2), Math.Abs(e![1]) * 3600, $"JD {S(jd)} {body} {S(lat)}");
                return rising == e[0] < 180 ? null : "sale por el oeste o se pone por el este";
            },
        };
    }

    // ---- Eclipses ----

    private Case EclipseCase()
    {
        // Ventana de un año desde un instante aleatorio (a veces, a caballo de 1800): el primer eclipse debe ser el del oráculo.
        double jd = rnd.Next(8) == 0 ? Switch - Range(0, 400) : Range(Start, End - 400);
        bool solar = rnd.Next(2) == 0;
        int sid = Sid();
        return new Case
        {
            Domain = "eclipses", Label = solar ? "solar" : "lunar", Query = $"E {S(jd)} {(solar ? 1 : 0)}",
            Check = e =>
            {
                Eclipse[] all = new EclipseSearch(eph).Find(jd, jd + 370, solar, !solar, Zodiac(sid));
                if (all.Length == 0) return "la aplicación no encuentra ninguno";
                Eclipse a = all[0];
                int f = (int)e![0];
                EclipseType type = (f & 32) != 0 ? EclipseType.Hybrid : (f & 4) != 0 ? EclipseType.Total : (f & 8) != 0
                    ? EclipseType.Annular : (f & 16) != 0 ? EclipseType.Partial : EclipseType.Penumbral;
                if (Math.Abs(a.MaximumJd - e[1]) > 1) return $"otro eclipse: {S(a.MaximumJd)} en vez de {S(e[1])}";
                report.Measure("eclipses", new Metric("instante del máximo", 1, false, 1, " s"), Math.Abs(a.MaximumJd - e[1]) * 86400, S(jd));
                if (a.Type != type) return $"tipo {a.Type} en vez de {type}";
                if (a.SarosSeries != (int)e[13] || a.SarosMember != (int)e[14]) return $"Saros {a.SarosSeries}/{a.SarosMember} en vez de {e[13]}/{e[14]}";
                report.Measure("eclipses", new Metric("magnitud", 1e-3, false, 1, ""), Math.Abs(a.Magnitude - e[11]), S(jd));
                if (solar)
                {
                    if (a.IsCentral != ((f & 1) != 0)) return "centralidad distinta";
                    double cos = Math.Sin(a.MaximumLatitude * Math.PI / 180) * Math.Sin(e[15] * Math.PI / 180) +
                                 Math.Cos(a.MaximumLatitude * Math.PI / 180) * Math.Cos(e[15] * Math.PI / 180) *
                                 Math.Cos((a.MaximumLongitude - e[16]) * Math.PI / 180);
                    report.Measure("eclipses", new Metric("lugar del máximo", 10, false, 1, " km"), Math.Acos(Math.Min(1, cos)) * 6371, S(jd));
                }
                else
                {
                    report.Measure("eclipses", new Metric("magnitud", 1e-3, false, 1, ""), Math.Abs(a.PenumbralMagnitude - e[12]), S(jd));
                }

                return null;
            },
        };
    }

    private IEnumerable<Case> PathCases()
    {
        double from = Range(Start, End - 3000);
        Eclipse[] all = new EclipseSearch(eph).Find(from, from + 3000, true, false, ZodiacSettings.Tropical);
        Eclipse[] central = all.Where(e => e.IsCentral && !double.IsNaN(e.TotalBeginJd)).ToArray();
        Eclipse eclipse = Pick(central);
        EclipsePath path = EclipsePath.Compute(eph, eclipse);
        for (int i = 0; i < 40 && path.Count > 1; i++)
        {
            double jd = Range(path.Times[0], path.Times[^1]);
            bool ok = path.TryInterpolate(jd, out double lat, out double lon);
            yield return new Case
            {
                Domain = "trayectoria de eclipse", Query = $"W {S(jd)}",
                Check = e =>
                {
                    if (!ok) return "sin punto dentro de la trayectoria";
                    if (e![0] == 0) return null;
                    double c = Math.Sin(lat * Math.PI / 180) * Math.Sin(e[1] * Math.PI / 180) +
                               Math.Cos(lat * Math.PI / 180) * Math.Cos(e[1] * Math.PI / 180) * Math.Cos((lon - e[2]) * Math.PI / 180);
                    report.Measure("trayectoria de eclipse", new Metric("línea central", 10, false, 1, " km"), Math.Acos(Math.Min(1, c)) * 6371, S(jd));
                    return null;
                },
            };
        }
    }

    // ---- Ciclos ----

    private Case Cycle()
    {
        CelestialBody a = Pick(Planets), b;
        do b = Pick(Planets); while (b == a);
        bool moon = a == CelestialBody.Moon || b == CelestialBody.Moon;
        double years = moon ? Range(0.2, 1.5) : a > CelestialBody.Mars && b > CelestialBody.Mars ? Range(20, 60) : Range(2, 12);
        double start = Range(Start, End - years * 366);
        if (start < Switch && start + years * 366 > Switch && rnd.Next(3) > 0) start = Switch + 10;
        double end = start + years * 365.25;
        int sid = Sid();
        int mode = rnd.Next(3); // 0: par en tránsito; 1: sobre un cuerpo natal; 2: ingresiones
        double orb = rnd.Next(2) == 0 ? 0 : Range(0.2, 3);
        AspectType[] aspects = Enum.GetValues<AspectType>().Where(_ => rnd.Next(2) == 0).DefaultIfEmpty(AspectType.Conjunction).ToArray();
        double natal = Range(2400000, 2460000);
        var query = new CycleQuery
        {
            TransitBodies = mode == 0 ? [a, b] : [a],
            IncludeTransitPairs = mode == 0,
            NatalBodies = mode == 1 ? [b] : [],
            NatalJulianDayUt = mode == 1 ? natal : null,
            Ingresses = mode == 2 ? IngressPoints.AllSigns : IngressPoints.None,
            Aspects = aspects, StationOrb = orb, StartJd = start, EndJd = end, Zodiac = Zodiac(sid),
        };
        CycleEvent[] events = new CycleSearch(eph).Run(query).Events;
        double target = mode == 1 ? eph.Calculate(natal, b, CalculationOptions.Geocentric(Zodiac(sid))).Longitude : 0;
        double[] angles = mode == 2
            ? Enumerable.Range(0, 12).Select(i => 30.0 * i).ToArray()
            : aspects.SelectMany(t => t switch
            {
                AspectType.Conjunction => new double[] { 0 }, AspectType.Opposition => [180], AspectType.Sextile => [60, 300],
                AspectType.Square => [90, 270], _ => [120, 240],
            }).ToArray();
        double step = moon ? 0.1 : 0.4;
        string natalText = mode == 0 ? Ipl(b).ToString() + " 0" : "-1 " + S(target);
        return new Case
        {
            Domain = "ciclos",
            Label = $"{a}–{b} modo {mode}",
            Query = $"C {Ipl(a)} {natalText} {sid} {S(start)} {S(end)} {S(step)} {S(orb)} {angles.Length} {string.Join(' ', angles.Select(S))}",
            Check = e =>
            {
                var expected = new List<(bool Station, double T, double Angle, double Rate, double Offset)>();
                for (int i = 0; i < e!.Length; i += 5) expected.Add((e[i] < 0, e[i + 1], e[i + 2], e[i + 3], e[i + 4]));
                var left = events.Select(v => (v.IsStation, T: v.JulianDayUt,
                    Angle: v.TargetKind == CycleTargetKind.SignIngress ? 30.0 * (int)v.TargetSign : v.PhaseAngle, v)).ToList();
                foreach (var x in expected)
                {
                    int k = left.FindIndex(y => y.IsStation == x.Station && y.Angle == x.Angle && Math.Abs(y.T - x.T) < 0.02 + (x.Station ? 0.5 : 0) + 2e-3 / Math.Max(1e-3, Math.Abs(x.Rate)));
                    if (k < 0)
                    {
                        // Bordes del rango o del orbe: a menos de 1" no hay discrepancia real.
                        if (x.T - start < 1e-3 || end - x.T < 1e-3 || (x.Station && (Math.Abs(orb - Math.Abs(x.Offset)) < 3e-4 || Math.Abs(x.Offset) < 3e-4))) continue;
                        return $"evento perdido: {(x.Station ? "estación" : "cruce")} JD {S(x.T)} ángulo {x.Angle} velocidad {S(x.Rate)} desvío {S(x.Offset)}";
                    }

                    CycleEvent v = left[k].v;
                    left.RemoveAt(k);
                    if (x.Station) report.Measure("ciclos", new Metric("distancia de la estación", 1), Math.Abs(v.Offset - x.Offset) * 3600, $"JD {S(x.T)}");
                    else report.Measure("ciclos", new Metric("cruce (tiempo × velocidad)", 1), Math.Abs(v.JulianDayUt - x.T) * Math.Abs(x.Rate) * 3600, $"JD {S(x.T)}");
                }

                foreach (var y in left)
                {
                    if (y.T - start < 1e-3 || end - y.T < 1e-3) continue;
                    if (y.IsStation && (Math.Abs(orb - Math.Abs(y.v.Offset)) < 3e-4 || Math.Abs(y.v.Offset) < 3e-4)) continue;
                    return $"evento de más: {(y.IsStation ? "estación" : "cruce")} JD {S(y.T)} ángulo {y.Angle}";
                }

                report.Count("ciclos (eventos)", expected.Count);
                return null;
            },
        };
    }

    // ---- Precálculo: lo que se dibuja en cada frame ----

    private IEnumerable<Case> TimelineCases()
    {
        bool topo = rnd.Next(2) == 0;
        GeoLocation place = new(Range(-60, 60), Range(-180, 180), 0);
        int sid = Sid();
        HouseSystem system = Pick(Systems);
        ZodiacSettings z = Zodiac(sid);
        var timeline = new SkyTimeline(eph, new SkyTimelineOptions
        {
            Bodies = Bodies, Topocentric = topo ? place : null, HouseLocation = place, HouseSystem = system,
            Ayanamsa = z.IsSidereal ? z.Ayanamsa : Ayanamsa.Lahiri, HalfSpanDays = Range(1, 4),
        });
        timeline.Build(Range(Start, End));
        if (timeline.Unavailable.Length > 0) report.Fail("precálculo", string.Join("; ", timeline.Unavailable));
        for (int i = 0; i < 6; i++)
        {
            double jd = Range(timeline.StartJd, timeline.EndJd);
            var frame = new ChartFrame();
            timeline.TryEvaluate(jd, z.Mode, frame);
            foreach (BodyPosition p in frame.Positions.ToArray())
                yield return new Case
                {
                    Domain = "precálculo", Label = $"{(p.Body == CelestialBody.TrueLilith ? "Lilith osculadora" : "cuerpo")}{(topo ? " topocéntrico" : "")} {Tag(sid)}",
                    Query = $"P {S(jd)} {Ipl(p.Body)} {sid} {(topo ? 1 : 0)} {S(place.Latitude)} {S(place.Longitude)} 0",
                    App = () => [p.Longitude, p.Latitude, 0, 0, 0, p.Declination],
                    Metrics = [Interpolated, Lat with { Tolerance = 2 }, new("(sin comparar)", double.PositiveInfinity), new("(sin comparar)", double.PositiveInfinity), new("(sin comparar)", double.PositiveInfinity), Dec with { Tolerance = 2 }],
                };
            if (!frame.HasHouses) continue;
            HouseCusps h = frame.Houses;
            string letter = "PKWERCOTBM"[Array.IndexOf(Systems, system)].ToString();
            yield return new Case
            {
                Domain = "precálculo", Label = $"casas {system} {Tag(sid)}", Query = $"H {S(jd)} {sid} {S(place.Latitude)} {S(place.Longitude)} @{letter}",
                App = () => Enumerable.Range(1, 12).Select(k => h[k]).Concat([h.Ascendant, h.Midheaven]).ToArray(),
                Metrics = Enumerable.Repeat(new Metric("cúspides", 1), 12).Concat([new("ASC", 1), new("MC", 1)]).ToArray(),
            };
        }
    }
}
