import sys
import swisseph as swe
# Uso: python3 generate_cycles_reference.py /ruta/a/ephe/ > ../PolarisDelta.Core.Tests/CycleReferenceData.cs
#      python3 generate_cycles_reference.py /ruta/a/ephe/ --early > ../PolarisDelta.Core.Tests/EarlyCycleReferenceData.cs
# Cada modo usa un solo bloque de ficheros (1800–2400 o 1200–1800): pyswisseph 2.10.03 corrompe memoria al pasar de
# sepl_18 a sepl_12 en un mismo proceso (el mismo defecto que SwissEphNet; ver EphemerisService.PrepareFor).
# Instantes de aspecto calculados con Swiss Ephemeris C (pyswisseph 2.10.03) y los mismos ficheros ephe/*.se1,
# con un barrido independiente (paso 0,25 días) y bisección de 60 iteraciones.
swe.set_ephe_path(sys.argv[1])
# Swiss Ephemeris C fija la aceleración de marea (ΔT) al leer el primer fichero .se1 (DE441: −25,936): la primera
# llamada de un proceso usaría aún la de por defecto. Se calienta antes de generar nada.
EARLY = len(sys.argv) > 2 and sys.argv[2] == "--early"
swe.calc_ut(swe.julday(1500 if EARLY else 2000, 1, 1, 0.0), swe.SUN, swe.FLG_SWIEPH)
NAMES = ["Sun","Moon","Mercury","Venus","Mars","Jupiter","Saturn","Uranus","Neptune","Pluto"]

def lon(jd, b, sid):
    flags = swe.FLG_SWIEPH | swe.FLG_SPEED | (swe.FLG_SIDEREAL if sid else 0)
    if sid: swe.set_sid_mode(swe.SIDM_LAHIRI, 0, 0)
    return swe.calc_ut(jd, b, flags)[0][0]

def w(d):
    d %= 360.0
    return d - 360.0 if d > 180.0 else d

def scan(a, b, natal_jd, angle, start, end, sid):
    target = (lambda t: lon(natal_jd, b, sid)) if natal_jd else (lambda t: lon(t, b, sid))
    f = lambda t: w(lon(t, a, sid) - target(t) - angle)
    out = []
    step = 0.25
    t = start; ft = f(t)
    while t < end:
        n = min(t + step, end); fn = f(n)
        if ft * fn <= 0 and abs(ft - fn) < 90 and fn != 0 or (ft != 0 and fn == 0):
            lo, hi, flo = t, n, ft
            for _ in range(60):
                m = 0.5 * (lo + hi); fm = f(m)
                if (fm < 0) == (flo < 0) and fm != 0: lo, flo = m, fm
                else: hi = m
            out.append(0.5 * (lo + hi))
        t, ft = n, fn
    return out

cases = []
def case(name, transit, target, natal, angles, y0, y1, sid):
    if (y0 < 1800) != EARLY:
        return
    natal_jd = swe.julday(1902, 3, 6, 21.5) if natal else None
    start, end = swe.julday(y0, 1, 1, 0.0), swe.julday(y1, 1, 1, 0.0)
    ev = []
    for ang in angles:
        for jd in scan(transit, target, natal_jd, ang, start, end, sid):
            ev.append((jd, ang))
    ev.sort()
    cases.append((name, transit, target, natal, angles, start, end, sid, ev))

if EARLY:
    # Efemérides 1200–1800 (sepl_12): seis siglos de grandes conjunciones en tramos de 200 años (máximo de una búsqueda).
    case("JupiterSaturnGreatConjunctions1201to1400", 5, 6, False, [0], 1201, 1400, False)
    case("JupiterSaturnGreatConjunctions1400to1600", 5, 6, False, [0], 1400, 1600, False)
    case("JupiterSaturnGreatConjunctions1600to1799", 5, 6, False, [0], 1600, 1799, False)
case("JupiterSaturnConjunctions", 5, 6, False, [0], 1980, 2022, False)
case("UranusPlutoSquares", 7, 9, False, [90, 270], 2011, 2016, False)
case("SunVenusConjunctions", 3, 0, False, [0], 2019, 2023, False)
case("SaturnReturnNatal1902", 6, 6, True, [0], 1925, 1935, False)
case("SaturnReturnNatal1902Lahiri", 6, 6, True, [0], 1925, 1935, True)
case("JupiterToNatalSun1902", 5, 0, True, [0, 60, 90, 120, 180, 240, 270, 300], 2026, 2031, False)
case("MarsToNatalMoon1902", 4, 1, True, [0, 90, 180, 270], 2026, 2029, False)
# Mundial: grandes conjunciones de dos siglos y ciclo Saturno–Neptuno (conjunción y oposición) en sideral.
case("JupiterSaturnGreatConjunctions1801to2000", 5, 6, False, [0], 1801, 2000, False)
case("SaturnNeptuneConjOpp1900to2000Lahiri", 6, 8, False, [0, 180], 1900, 2000, True)

# Referencias fijas: ingresiones (comienzos de signo) y ángulos natales (ASC/MC con swe_houses_ex).
# Madrid para la carta de ejemplo (GeoNames 3117735).
NATAL_LAT, NATAL_LON = 40.4165, -3.70256
fixed_cases = []

def solcross_events(lons, start, end, sid):
    flags = swe.FLG_SWIEPH | (swe.FLG_SIDEREAL if sid else 0)
    if sid: swe.set_sid_mode(swe.SIDM_LAHIRI, 0, 0)
    ev = []
    for x in lons:
        t = start
        while True:
            jd = swe.solcross_ut(x, t, flags)
            if jd > end: break
            ev.append((jd, int(x)))
            t = jd + 1.0
    ev.sort()
    return ev

def fixed_scan_events(body, lon_targets, angles, start, end, sid):
    ev = []
    for key, x in lon_targets:
        for ang in angles:
            f = lambda t: w(lon(t, body, sid) - x - ang)
            step = 0.25
            t = start; ft = f(t)
            while t < end:
                n = min(t + step, end); fn = f(n)
                if ft * fn <= 0 and abs(ft - fn) < 90 and fn != 0:
                    lo, hi, flo = t, n, ft
                    for _ in range(60):
                        m = 0.5 * (lo + hi); fm = f(m)
                        if (fm < 0) == (flo < 0) and fm != 0: lo, flo = m, fm
                        else: hi = m
                    ev.append((0.5 * (lo + hi), key, ang))
                t, ft = n, fn
    ev.sort()
    return ev

def natal_angles(sid):
    natal_jd = swe.julday(1902, 3, 6, 21.5)
    flags = swe.FLG_SIDEREAL if sid else 0
    if sid: swe.set_sid_mode(swe.SIDM_LAHIRI, 0, 0)
    cusps, ascmc = swe.houses_ex(natal_jd, NATAL_LAT, NATAL_LON, b'O', flags)
    return ascmc[0], ascmc[1]

def fcase(name, transit, kind, angles, y0, y1, sid):
    if (y0 < 1800) != EARLY:
        return
    start, end = swe.julday(y0, 1, 1, 0.0), swe.julday(y1, 1, 1, 0.0)
    if kind == "Cardinal" and transit == 0:
        ev = [(jd, x // 30, 0) for jd, x in solcross_events([0, 90, 180, 270], start, end, sid)]
    elif kind in ("Cardinal", "AllSigns"):
        signs = [0, 3, 6, 9] if kind == "Cardinal" else list(range(12))
        ev = fixed_scan_events(transit, [(k, 30.0 * k) for k in signs], [0], start, end, sid)
    else:
        asc, mc = natal_angles(sid)
        ev = fixed_scan_events(transit, [(0, asc), (1, mc)], angles, start, end, sid)
    fixed_cases.append((name, transit, kind, angles, start, end, sid, ev))

if EARLY:
    fcase("SunCardinalIngresses1492to1500Lahiri", 0, "Cardinal", [0], 1492, 1500, True)
fcase("SunCardinalIngresses2020to2030", 0, "Cardinal", [0], 2020, 2030, False)
fcase("SunCardinalIngresses2020to2025Lahiri", 0, "Cardinal", [0], 2020, 2025, True)
fcase("MarsSignIngresses2026to2028", 4, "AllSigns", [0], 2026, 2028, False)
fcase("JupiterToNatalAscMc1902", 5, "Angles", [0, 90, 180, 270], 2026, 2038, False)
fcase("SaturnToNatalAscMc1902Lahiri", 6, "Angles", [0, 90, 180, 270], 2026, 2040, True)

# Estaciones que tocan el aspecto sin cruzarlo: extremos de la fase (velocidad relativa 0) con |fase − θ| <= orbe
# que se dan la vuelta antes de llegar al aspecto.
station_cases = []

def rel_speed(t, a, b, natal, sid):
    flags = swe.FLG_SWIEPH | swe.FLG_SPEED | (swe.FLG_SIDEREAL if sid else 0)
    if sid: swe.set_sid_mode(swe.SIDM_LAHIRI, 0, 0)
    va = swe.calc_ut(t, a, flags)[0][3]
    vb = 0.0 if natal else swe.calc_ut(t, b, flags)[0][3]
    return va - vb

def scase(name, transit, targets, natal, angles, orb, y0, y1, sid):
    if (y0 < 1800) != EARLY:
        return
    natal_jd = swe.julday(1902, 3, 6, 21.5)
    start, end = swe.julday(y0, 1, 1, 0.0), swe.julday(y1, 1, 1, 0.0)
    ev = []
    for b in targets:
        target_lon = (lambda t: lon(natal_jd, b, sid)) if natal else (lambda t: lon(t, b, sid))
        r = lambda t: rel_speed(t, transit, b, natal, sid)
        step = 0.25
        t = start; rt = r(t)
        while t < end:
            n = min(t + step, end); rn = r(n)
            if rt * rn < 0:
                lo, hi, rlo = t, n, rt
                for _ in range(60):
                    m = 0.5 * (lo + hi); rm = r(m)
                    if (rm < 0) == (rlo < 0): lo, rlo = m, rm
                    else: hi = m
                ts = 0.5 * (lo + hi)
                minimum = rt < 0  # la fase baja y luego sube
                for ang in angles:
                    g = w(lon(ts, transit, sid) - target_lon(ts) - ang)
                    if abs(g) <= orb and ((minimum and g > 0) or (not minimum and g < 0)):
                        ev.append((ts, b, ang, g))
            t, rt = n, rn
    ev.sort()
    station_cases.append((name, transit, targets, natal, angles, orb, start, end, sid, ev))

ALL_ANGLES = [0, 60, 90, 120, 180, 240, 270, 300]
scase("MarsStationsNearNatalPoints1902", 4, list(range(10)), True, ALL_ANGLES, 1.0, 2026, 2040, False)
scase("MercuryStationsNearNatalPoints1902Lahiri", 2, list(range(10)), True, ALL_ANGLES, 1.0, 2026, 2030, True)
scase("MercuryJupiterNearMisses2020to2030", 2, [5], False, ALL_ANGLES, 2.0, 2020, 2030, False)

o = []
o.append("// <auto-generated>")
o.append("// Instantes de aspecto de referencia calculados con Swiss Ephemeris C 2.10.03 (pyswisseph) y los mismos")
o.append("// ficheros ephe/*.se1. Script: tests/tools/generate_cycles_reference.py")
o.append("// </auto-generated>")
o.append("using PolarisDelta.Core.Astro;\n\nnamespace PolarisDelta.Core.Tests;\n")
o.append("internal static class %s\n{" % ("EarlyCycleReferenceData" if EARLY else "CycleReferenceData"))
o.append("    /// <summary>Carta de ejemplo de la aplicación: 1902-03-06 21:30 Madrid (hora media de Greenwich).</summary>")
o.append("    public const double NatalJd = %.9f;\n" % swe.julday(1902, 3, 6, 21.5))
o.append("    public static readonly CycleReferenceCase[] Cases =\n    [")
for name, a, b, natal, angles, start, end, sid, ev in cases:
    o.append("        new(\"%s\", CelestialBody.%s, CelestialBody.%s, %s, [%s], %.9f, %.9f, %s," % (
        name, NAMES[a], NAMES[b], "true" if natal else "false", ", ".join("%d" % x for x in angles), start, end,
        "true" if sid else "false"))
    o.append("        [")
    for jd, ang in ev:
        o.append("            new(%.9f, %d)," % (jd, ang))
    o.append("        ]),")
o.append("    ];\n")
o.append("    /// <summary>Lugar de la carta de ejemplo para el ASC y el MC natales (Madrid).</summary>")
o.append("    public const double NatalLatitude = %r;" % NATAL_LAT)
o.append("    public const double NatalLongitude = %r;\n" % NATAL_LON)
o.append("    /// <summary>Ingresiones (Sol: swe_solcross_ut) y aspectos a ASC/MC natales. Target: signo o ángulo (0 ASC, 1 MC).</summary>")
o.append("    public static readonly FixedReferenceCase[] FixedCases =\n    [")
for name, a, kind, angles, start, end, sid, ev in fixed_cases:
    o.append("        new(\"%s\", CelestialBody.%s, \"%s\", [%s], %.9f, %.9f, %s," % (
        name, NAMES[a], kind, ", ".join("%d" % x for x in angles), start, end, "true" if sid else "false"))
    o.append("        [")
    for jd, key, ang in ev:
        o.append("            new(%.9f, %d, %d)," % (jd, key, ang))
    o.append("        ]),")
o.append("    ];\n")
o.append("    /// <summary>Estaciones que se acercan al aspecto sin cruzarlo (extremos de la fase dentro del orbe).</summary>")
o.append("    public static readonly StationReferenceCase[] StationCases =\n    [")
for name, a, targets, natal, angles, orb, start, end, sid, ev in station_cases:
    o.append("        new(\"%s\", CelestialBody.%s, [%s], %s, [%s], %.1f, %.9f, %.9f, %s," % (
        name, NAMES[a], ", ".join("CelestialBody." + NAMES[b] for b in targets), "true" if natal else "false",
        ", ".join("%d" % x for x in angles), orb, start, end, "true" if sid else "false"))
    o.append("        [")
    for jd, b, ang, g in ev:
        o.append("            new(%.9f, CelestialBody.%s, %d, %.9f)," % (jd, NAMES[b], ang, g))
    o.append("        ]),")
o.append("    ];\n}")
print("\n".join(o))
