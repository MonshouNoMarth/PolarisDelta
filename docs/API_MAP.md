# Mapa de API — PolarisDelta

Índice **generado** de cada script: tipos, campos/propiedades/eventos no privados y la firma de todos los
constructores y métodos (cualquier visibilidad), sin cuerpos. `Lnn` = línea en el fichero.
Consultarlo antes de abrir los `.cs`; abrir el fichero solo para leer o cambiar un cuerpo concreto.

Regenerar tras cada cambio de firmas: `dotnet run --project tools/ApiMap` (no editar a mano).
Leyenda: `+` público · `~` internal · `#` protected · `-` privado. Los tests solo listan sus casos.

## src/Core/ (96 ficheros)

### `src/Core/Astro/AmbiguousTimePolicy.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public enum AmbiguousTimePolicy`**
  - Reject, PreferStandardTime, PreferDaylightTime

### `src/Core/Astro/AngleMath.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public static class AngleMath`** — Utilidades angulares en grados (double).
  - L9 `+ static double Normalize360(double degrees)` — Normaliza a [0, 360).
  - L18 `+ static double Normalize180(double degrees)` — Normaliza a (-180, 180].
  - L25 `+ static double Separation(double a, double b)` — Separación angular mínima entre dos longitudes, en [0, 180].
  - L27 `+ static ZodiacSign SignOf(double longitude)`

### `src/Core/Astro/ArabicParts.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public static class ArabicParts`** — Partes (lotes) calculadas a partir de longitudes eclípticas.
  - L10 `+ static bool IsDayChart(double sunLongitude, double ascendant)` — Carta diurna si el Sol está sobre el horizonte, es decir, en las casas VII–XII: el arco eclíptico desde el As…
  - L14 `+ static double PartOfFortune(double ascendant, double sunLongitude, double moonLongitude)` — Parte de la Fortuna: diurna ASC + Luna − Sol; nocturna ASC + Sol − Luna.

### `src/Core/Astro/Aspect.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public readonly struct Aspect`** — Aspecto detectado entre dos cuerpos.
  - L6 `+ Aspect(CelestialBody first, CelestialBody second, AspectType type, double exactAngle, double separation, double orb, bool isApplying, double maxOrb)`
  - L19 `+ CelestialBody First { get; }`
  - L21 `+ CelestialBody Second { get; }`
  - L23 `+ AspectType Type { get; }`
  - L26 `+ double ExactAngle { get; }` — Ángulo exacto del aspecto (0, 60, 90, 120, 180).
  - L29 `+ double Separation { get; }` — Separación angular real entre ambos cuerpos, en [0, 180].
  - L32 `+ double Orb { get; }` — Distancia al aspecto exacto: \|separación − ángulo exacto\|.
  - L35 `+ bool IsApplying { get; }` — True si el orbe está disminuyendo (aplicativo); false si aumenta (separativo).
  - L38 `+ double MaxOrb { get; }` — Orbe máximo admitido por la definición que lo detectó (grados).
  - L41 `+ double Exactness { get; }` — Exactitud en [0, 1]: 1 = aspecto exacto, 0 = en el límite del orbe.

### `src/Core/Astro/AspectCalculator.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public static class AspectCalculator`** — Búsqueda de aspectos sin asignaciones: escribe en un Span{T} proporcionado.
  - L12 `+ static bool TryFind(in BodyPosition a, in BodyPosition b, ReadOnlySpan<AspectDefinition> definitions, out Aspect aspect)` — Evalúa un par de posiciones.
  - L51 `+ static int FindWithin(ReadOnlySpan<BodyPosition> positions, ReadOnlySpan<AspectDefinition> definitions, Span<Aspect> destination)` — Aspectos entre todos los pares de positions.
  - L72 `+ static int FindBetween(ReadOnlySpan<BodyPosition> moving, ReadOnlySpan<BodyPosition> fixedPositions, ReadOnlySpan<AspectDefinition> definitions, Span<Aspect> destination)` — Aspectos cruzados (p. ej. tránsitos moving sobre natales fixedPositions).

### `src/Core/Astro/AspectDefinition.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public readonly struct AspectDefinition`** — Aspecto buscado: ángulo exacto y orbe máximo admitido (grados).
  - L6 `+ AspectDefinition(AspectType type, double angle, double maxOrb)`
  - L13 `+ AspectType Type { get; }`
  - L15 `+ double Angle { get; }`
  - L17 `+ double MaxOrb { get; }`
  - L20 `+ static readonly AspectDefinition[] Major` — Aspectos mayores ptolemaicos con orbes estándar (8/8/7/7/5).

### `src/Core/Astro/AspectType.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public enum AspectType`**
  - Conjunction, Sextile, Square, Trine, Opposition

### `src/Core/Astro/Ayanamsa.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public enum Ayanamsa`** — Ayanamsas soportadas.
  - FaganBradley = 0, Lahiri = 1, DeLuce = 2, Raman = 3, Ushashashi = 4, Krishnamurti = 5, DjwhalKhul = 6, Yukteshwar = 7, JnBhasin = 8, BabylonianHuber = 12, Aldebaran15Tau = 14, Hipparchos = 15, Sassanian = 16, GalacticCenter0Sag = 17, J2000 = 18, TrueCitra = 27, TrueRevati = 28, TruePushya = 29, GalacticCenterCochrane = 40

### `src/Core/Astro/BodyPosition.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public readonly struct BodyPosition`** — Posición eclíptica (en el zodiaco solicitado) y declinación ecuatorial de un cuerpo para un instante.
  - L9 `+ BodyPosition( CelestialBody body, double longitude, double latitude, double distanceAu, double longitudeSpeed, double declination)`
  - L25 `+ CelestialBody Body { get; }`
  - L28 `+ double Longitude { get; }` — Longitud eclíptica [0, 360).
  - L31 `+ double Latitude { get; }` — Latitud eclíptica.
  - L33 `+ double DistanceAu { get; }`
  - L36 `+ double LongitudeSpeed { get; }` — Velocidad en longitud (°/día).
  - L39 `+ double Declination { get; }` — Declinación ecuatorial (independiente del zodiaco).
  - L41 `+ bool IsRetrograde { get; }`
  - L43 `+ ZodiacSign Sign { get; }`

### `src/Core/Astro/CelestialBodies.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public static class CelestialBodies`** — Conjuntos predefinidos de cuerpos (arrays compartidos de solo lectura por convención).
  - L7 `+ static readonly CelestialBody[] Planets` — Sol a Plutón.
  - L14 `+ static readonly CelestialBody[] All` — Planetas, nodos, Lilith y Eris.
  - L23 `+ static readonly CelestialBody[] AspectDefault` — Cuerpos entre los que se buscan aspectos por defecto (planetas + nodo verdadero).

### `src/Core/Astro/CelestialBody.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public enum CelestialBody`** — Cuerpos y puntos calculables.
  - Sun, Moon, Mercury, Venus, Mars, Jupiter, Saturn, Uranus, Neptune, Pluto, MeanNode, TrueNode, MeanLilith, TrueLilith, Eris

### `src/Core/Astro/ChartAngle.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public enum ChartAngle`** — Ángulos de una carta que se pueden usar como punto de referencia fijo.
  - Ascendant, Midheaven

### `src/Core/Astro/CivilTime.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public static class CivilTime`** — Conversión de hora civil local a UTC con las reglas reales de la zona horaria IANA (incluido el horario de ve…
  - L13 `+ const string LocalMeanTime = "LMT"` — Zona especial: hora local media del lugar (desfase = longitud este / 15° por hora).
  - L16 `+ static bool IsLocalMeanTime(string? timeZoneId)` — True si timeZoneId es la hora local media («LMT», sin distinguir mayúsculas).
  - L23 `+ static DateTime ToUtc(DateTime local, string timeZoneId, double longitude, AmbiguousTimePolicy ambiguity = AmbiguousTimePolicy.Reject)` — Como ToUtc(DateTime, string, AmbiguousTimePolicy), pero admite también LocalMeanTime, que necesita la longitu…
  - L44 `+ static DateTime ToUtc(DateTime local, string timeZoneId, AmbiguousTimePolicy ambiguity = AmbiguousTimePolicy.Reject)` — Convierte una fecha/hora civil (sin zona) a UTC.
  - L75 `+ static bool IsAmbiguous(DateTime local, string? timeZoneId)` — True si la hora de pared se repite en la zona (salida del horario de verano).
  - L90 `+ static TimeSpan OffsetAt(DateTime local, string timeZoneId)` — Desfase UTC vigente en la zona para una hora civil no ambigua.

### `src/Core/Astro/CivilZone.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public sealed class CivilZone`** — Zona horaria IANA con su historia completa, al segundo: la tabla de cambios de data/tz/zones.tsv.gz, incrusta…
  - L32 `- CivilZone(string id, long[] instants, long[] offsets)`
  - L40 `+ string Id { get; }` — Identificador IANA.
  - L43 `+ static string DatabaseVersion { get; }` — Versión de la base de datos IANA incluida (p. ej. 2026a).
  - L57 `+ static CivilZone Find(string timeZoneId)` — Zona por su identificador IANA (distingue mayúsculas) o por un alias.
  - L72 `+ TimeSpan OffsetAt(DateTime utc)` — Desfase respecto a UTC en un instante.
  - L79 `+ int OffsetsAtWall(DateTime wall, out TimeSpan smaller, out TimeSpan larger)` — Desfases posibles de una hora de pared: 0 si no existe (salto al adelantar el reloj), 1 lo normal, 2 si se re…
  - L106 `- int CountUntil(long utcTicks)` — Cambios de desfase ocurridos hasta el instante, incluido (índice de su periodo en _offsets).
  - L120 `- static CivilZone Parse(string id, string line)`
  - L139 `- static long Seconds(ReadOnlySpan<char> text)`
  - L143 `- static Dictionary<string, string> Lines()` — Línea de cada zona, sin interpretar.

### `src/Core/Astro/CuspBuffer.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`[InlineArray(12)] internal struct CuspBuffer`** — Almacén en línea de 12 cúspides (sin asignación en el heap).

### `src/Core/Astro/Dignities.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public static class Dignities`** — Clasificación técnica de dignidades esenciales (regencias modernas para Urano, Neptuno, Plutón).
  - L6 `+ static EssentialDignity Of(CelestialBody body, ZodiacSign sign)`
  - L19 `+ static SolarProximity SolarProximityOf(in BodyPosition body, double sunLongitude)` — Cazimi (≤ 0°17') o combustión (≤ 8°30') respecto al Sol.
  - L31 `- static ZodiacSign Opposite(ZodiacSign sign)`
  - L33 `- static bool IsDomicile(CelestialBody body, ZodiacSign sign)`
  - L48 `- static ZodiacSign? Exaltation(CelestialBody body)`

### `src/Core/Astro/Dms.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public readonly struct Dms`** — Longitud zodiacal descompuesta en signo, grados, minutos y segundos de arco, redondeada al segundo de arco má…
  - L13 `- Dms(ZodiacSign sign, int degrees, int minutes, int seconds)`
  - L21 `+ ZodiacSign Sign { get; }`
  - L24 `+ int Degrees { get; }` — Grados dentro del signo, 0–29.
  - L26 `+ int Minutes { get; }`
  - L28 `+ int Seconds { get; }`
  - L30 `+ static Dms FromLongitude(double longitude)`
  - L43 `+ static int FormatSigned(double degrees, Span<char> destination)` — Escribe un ángulo con signo (latitud, declinación, velocidad) como ±DDD°MM'SS" sin asignar memoria.
  - L61 `+ int FormatInSign(Span<char> destination)` — Escribe DD°MM'SS" (grados dentro del signo) sin asignar memoria.
  - L72 `+ override string ToString()`
  - L79 `- static int WriteNumber(int value, int minDigits, Span<char> destination)`

### `src/Core/Astro/EssentialDignity.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public enum EssentialDignity`**
  - None, Domicile, Exaltation, Detriment, Fall

### `src/Core/Astro/FixedStarPosition.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public readonly struct FixedStarPosition`**
  - L5 `+ FixedStarPosition(string name, double longitude, double latitude, double declination)`
  - L14 `+ string Name { get; }` — Nombre devuelto por Swiss Ephemeris (p. ej. Regulus,alLeo).
  - L16 `+ double Longitude { get; }`
  - L18 `+ double Latitude { get; }`
  - L20 `+ double Declination { get; }`

### `src/Core/Astro/GeoLocation.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public readonly struct GeoLocation`** — Posición geográfica del observador.
  - L8 `+ GeoLocation(double latitude, double longitude, double altitudeMeters = 0)`
  - L22 `+ double Latitude { get; }`
  - L24 `+ double Longitude { get; }`
  - L26 `+ double AltitudeMeters { get; }`

### `src/Core/Astro/HouseCusps.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public readonly struct HouseCusps`** — Cúspides I–XII y ángulos de una carta.
  - L10 `~ HouseCusps( HouseSystem system, in CuspBuffer cusps, double ascendant, double midheaven, double armc, double vertex)`
  - L26 `+ HouseSystem System { get; }`
  - L28 `+ double Ascendant { get; }`
  - L30 `+ double Midheaven { get; }`
  - L32 `+ double Descendant { get; }`
  - L34 `+ double ImumCoeli { get; }`
  - L37 `+ double Armc { get; }` — Ascensión recta del Medio Cielo (tiempo sidéreo local en grados).
  - L39 `+ double Vertex { get; }`
  - L42 `+ double this[int house] { get; }` — Cúspide de la casa house (1–12).
  - L55 `+ int HouseOf(double longitude)` — Casa (1–12) que contiene la longitud eclíptica dada, según los arcos entre cúspides consecutivas.

### `src/Core/Astro/HouseSystem.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public enum HouseSystem`** — Sistemas de casas soportados (mapeados a la letra de swe_houses_ex).
  - Placidus, Koch, WholeSign, Equal, Regiomontanus, Campanus, Porphyry, Topocentric, Alcabitius, Morinus

### `src/Core/Astro/J2000Ecliptic.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`internal static class J2000Ecliptic`** — Eclíptica media de J2000 respecto a la de la fecha.
  - L17 `- static double Centuries(double jd)`
  - L20 `+ static double Obliquity(double jd)` — Inclinación (grados) del ecuador medio de la fecha sobre la eclíptica de J2000 (ω_A).
  - L30 `+ static void FromDate(double jd, double ayanamsa, double longitude, double latitude, out double j2000Longitude, out double j2000Latitude)` — Pasa una posición eclíptica de la fecha a la eclíptica de J2000 (longitud desde el equinoccio de J2000).

### `src/Core/Astro/JulianDate.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public static class JulianDate`** — Conversión día juliano ↔ fecha del calendario gregoriano (Meeus, Astronomical Algorithms, cap. 7) sin asignac…
  - L12 `+ static double ToJulianDay(int year, int month, int day, double hour)` — Día juliano de una fecha gregoriana y hora decimal (mismo resultado que swe_julday).
  - L30 `+ static double ToJulianDayFromJulianCalendar(int year, int month, int day, double hour)` — Día juliano de una fecha del calendario juliano (Meeus cap. 7 con B = 0; mismo resultado que swe_julday con S…
  - L45 `+ static DateTime JulianCalendarToGregorian(int year, int month, int day)` — Convierte una fecha del calendario juliano a la misma jornada en el gregoriano (proléptico antes de 1582), qu…
  - L55 `+ static void FromJulianDay(double jd, out int year, out int month, out int day, out int hour, out int minute, out int second)` — Fecha y hora redondeadas al segundo (con acarreo al día siguiente).

### `src/Core/Astro/SolarProximity.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public enum SolarProximity`**
  - None, Cazimi, Combust

### `src/Core/Astro/ZodiacMode.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public enum ZodiacMode`**
  - Tropical, Sidereal

### `src/Core/Astro/ZodiacSettings.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public readonly struct ZodiacSettings : System.IEquatable<ZodiacSettings>`** — Sistema de referencia zodiacal: tropical, o sideral con una ayanamsa concreta.
  - L6 `+ ZodiacSettings(ZodiacMode mode, Ayanamsa ayanamsa = Ayanamsa.Lahiri)`
  - L12 `+ ZodiacMode Mode { get; }`
  - L15 `+ Ayanamsa Ayanamsa { get; }` — Solo se usa si Mode es ZodiacMode.Sidereal.
  - L17 `+ bool IsSidereal { get; }`
  - L19 `+ static ZodiacSettings Tropical { get; }`
  - L21 `+ static ZodiacSettings Sidereal(Ayanamsa ayanamsa)`
  - L23 `+ bool Equals(ZodiacSettings other)`
  - L26 `+ override bool Equals(object? obj)`
  - L28 `+ override int GetHashCode()`
  - L30 `+ static bool operator ==(ZodiacSettings left, ZodiacSettings right)`
  - L32 `+ static bool operator !=(ZodiacSettings left, ZodiacSettings right)`

### `src/Core/Astro/ZodiacSign.cs`  ·  ns `PolarisDelta.Core.Astro`
- **`public enum ZodiacSign`**
  - Aries, Taurus, Gemini, Cancer, Leo, Virgo, Libra, Scorpio, Sagittarius, Capricorn, Aquarius, Pisces

### `src/Core/AstroMap/AstroCartography.cs`  ·  ns `PolarisDelta.Core.AstroMap`
- **`public static class AstroCartography`** — Geometría de la astrocartografía (líneas de ángulo in mundo): dados la ascensión recta α, la declinación δ de…
  - L23 `+ const double HourAngleStep = 2.0` — Paso en H₀ del muestreo de las curvas de horizonte (grados).
  - L26 `+ const double LatitudeStep = 1.0` — Paso en latitud del muestreo de las curvas de horizonte (grados).
  - L29 `+ const int MaxCurvePoints = 91 + 179 + 2` — Puntos máximos de una curva de horizonte con los pasos por defecto.
  - L34 `+ static double MidheavenLongitude(double rightAscension, double siderealTime)` — Longitud geográfica (−180°, 180°] donde el cuerpo culmina.
  - L38 `+ static double ImumCoeliLongitude(double rightAscension, double siderealTime)` — Longitud geográfica (−180°, 180°] donde el cuerpo pasa por el meridiano inferior.
  - L45 `+ static bool TryHorizonLongitude(double rightAscension, double declination, double siderealTime, double latitude, bool rising, out double longitude)` — Longitud geográfica donde el cuerpo sale (rising) o se pone a la latitud latitude.
  - L68 `+ static int HorizonCurve(double rightAscension, double declination, double siderealTime, Span<double> latitudes, Span<double> rising, Span<double> setting)` — Curva completa del horizonte de un cuerpo: para cada punto, latitud y longitudes de salida (ascendente) y de…

### `src/Core/AstroMap/AstroMapLines.cs`  ·  ns `PolarisDelta.Core.AstroMap`
- **`public sealed class AstroMapLines`** — Líneas de astrocartografía (MC, IC, ascendente y descendente) y, si se da un lugar, de Espacio Local (acimut…
  - L26 `+ AstroMapLines(int bodyCapacity = ChartFrame.MaxBodies)`
  - L43 `+ int Count { get; private set; }` — Cuerpos calculados en el último Compute.
  - L46 `+ double JulianDayUt { get; private set; }` — Día juliano UT del último cálculo.
  - L49 `+ double SiderealTime { get; private set; }` — Tiempo sidéreo aparente de Greenwich usado (grados).
  - L52 `+ bool HasLocalSpace { get; private set; }` — True si el último cálculo incluyó Espacio Local.
  - L55 `+ GeoLocation LocalSpaceOrigin { get; private set; }` — Lugar de origen del Espacio Local (válido si HasLocalSpace).
  - L58 `+ double AzimuthAt(int index)` — Acimut (grados desde el norte hacia el este) del cuerpo visto desde LocalSpaceOrigin.
  - L61 `+ double AltitudeAt(int index)` — Altura verdadera (grados) del cuerpo visto desde LocalSpaceOrigin.
  - L64 `+ ReadOnlySpan<double> LocalSpaceLatitudes(int index)` — Latitudes del círculo máximo de Espacio Local (0° a 360° desde el origen, rumbo = acimut).
  - L68 `+ ReadOnlySpan<double> LocalSpaceLongitudes(int index)` — Longitudes del círculo máximo de Espacio Local, punto a punto con LocalSpaceLatitudes.
  - L71 `+ CelestialBody BodyAt(int index)`
  - L74 `+ double RightAscensionAt(int index)` — Ascensión recta de la fecha (grados) del cuerpo index.
  - L77 `+ double DeclinationAt(int index)` — Declinación (grados) del cuerpo index.
  - L80 `+ double MidheavenLongitude(int index)` — Longitud geográfica (−180°, 180°] de la línea MC (la IC está a 180°).
  - L83 `+ double ImumCoeliLongitude(int index)` — Longitud geográfica (−180°, 180°] de la línea IC.
  - L86 `+ ReadOnlySpan<double> CurveLatitudes(int index)` — Latitudes de la curva de horizonte (ver AstroCartography.HorizonCurve).
  - L90 `+ ReadOnlySpan<double> AscendantLongitudes(int index)` — Longitudes de la línea del ascendente, punto a punto con CurveLatitudes.
  - L94 `+ ReadOnlySpan<double> DescendantLongitudes(int index)` — Longitudes de la línea del descendente, punto a punto con CurveLatitudes.
  - L104 `+ void Compute(ChartFrame frame, GeoLocation? localSpaceOrigin = null)` — Calcula las líneas de todos los cuerpos de frame (como mucho la capacidad).
  - L150 `+ int IndexOf(CelestialBody body)` — Índice del cuerpo en el último cálculo, o −1.

### `src/Core/AstroMap/LocalSpace.cs`  ·  ns `PolarisDelta.Core.AstroMap`
- **`public static class LocalSpace`** — Espacio Local: dirección (acimut) de cada cuerpo en el horizonte de un lugar y el círculo máximo que sale del…
  - L13 `+ const double GreatCircleStep = 2.0` — Paso en distancia angular del muestreo de un círculo máximo (grados).
  - L16 `+ const int GreatCirclePoints = 181` — Puntos de un círculo máximo completo (0° a 360°, ambos incluidos).
  - L26 `+ static double Azimuth(double rightAscension, double declination, double siderealTime, double latitude, double longitude, out double altitude)` — Acimut (grados desde el norte hacia el este, 0–360) y altura verdadera de un cuerpo de ascensión recta rightA…
  - L44 `+ static void Destination(double latitude, double longitude, double azimuth, double distance, out double destinationLatitude, out double destinationLongitude)` — Punto a distancia angular distance (grados) de (latitude, longitude) siguiendo el rumbo inicial azimuth por u…
  - L62 `+ static int GreatCircle(double latitude, double longitude, double azimuth, Span<double> latitudes, Span<double> longitudes)` — Círculo máximo completo que sale del lugar con rumbo azimuth: GreatCirclePoints puntos de 0° a 360° de distan…

### `src/Core/Cycles/CycleEvent.cs`  ·  ns `PolarisDelta.Core.Cycles`
- **`public readonly struct CycleEvent`** — Instante exacto en que la fase entre un cuerpo en tránsito y otro punto (otro tránsito, un punto natal o el c…
  - L16 `+ CycleEvent(double julianDayUt, CelestialBody transit, CycleTargetKind targetKind, CelestialBody target, ChartAngle targetAngle, ZodiacSign targetSign, double phaseAngle, AspectType aspect, double transitLongitude, double transitSpeed, double targetLongitude, double targetSpeed, double residualArcsec, bool isStation = false)`
  - L38 `- CycleEvent(in CycleEvent source, int pass, int passCount)`
  - L46 `+ double JulianDayUt { get; }` — Instante exacto (día juliano UT).
  - L49 `+ CelestialBody Transit { get; }` — Cuerpo en tránsito (primer término de la fase).
  - L51 `+ CycleTargetKind TargetKind { get; }`
  - L54 `+ CelestialBody Target { get; }` — Cuerpo de referencia (natal fijo u otro tránsito); sin significado para ángulos e ingresiones.
  - L57 `+ ChartAngle TargetAngle { get; }` — Ángulo natal de referencia; solo con CycleTargetKind.NatalAngle.
  - L60 `+ ZodiacSign TargetSign { get; }` — Signo cuyo comienzo se cruza; solo con CycleTargetKind.SignIngress.
  - L63 `+ bool TargetIsNatal { get; }` — La referencia es un punto de la carta natal (cuerpo o ángulo).
  - L66 `+ bool TargetIsFixed { get; }` — La referencia es una longitud fija (punto natal o comienzo de signo), no otro tránsito.
  - L69 `+ int TargetKey { get; }` — Clave entera de la referencia (tipo + cuerpo, ángulo o signo), para agrupar sin asignar.
  - L77 `+ static int TargetKeyOf(CycleTargetKind kind, int id)` — Clave de TargetKey para un tipo y su cuerpo, ángulo o signo (como entero).
  - L82 `+ double PhaseAngle { get; }` — Ángulo de fase λ(tránsito) − λ(referencia) en [0, 360): 90 es la cuadratura creciente y 270 la menguante.
  - L84 `+ AspectType Aspect { get; }`
  - L87 `+ bool IsWaxing { get; }` — Fase creciente (0° < fase < 180°).
  - L90 `+ bool IsWaning { get; }` — Fase menguante (180° < fase < 360°).
  - L93 `+ double TransitLongitude { get; }` — Longitud del tránsito en el zodiaco de la búsqueda.
  - L96 `+ double TransitSpeed { get; }` — Velocidad en longitud del tránsito (°/día); negativa si está retrógrado.
  - L98 `+ double TargetLongitude { get; }`
  - L101 `+ double TargetSpeed { get; }` — Velocidad de la referencia (0 si es una longitud fija).
  - L104 `+ double RelativeSpeed { get; }` — Velocidad de la fase (°/día): positiva si el tránsito avanza respecto a la referencia.
  - L108 `+ double ResidualArcsec { get; }` — \|fase − ángulo\| en el instante devuelto, en segundos de arco (comprobación del refinado); 0 en las estaciones…
  - L115 `+ bool IsStation { get; }` — Estación que toca el aspecto sin cruzarlo: la fase se detiene (velocidad relativa 0) a menos del orbe pedido…
  - L119 `+ double Offset { get; }` — Fase real − ángulo del aspecto (grados, en (−180, 180]): ~0 en un cruce exacto; en una estación, lo que le fa…
  - L122 `+ int Pass { get; }` — Pasada dentro de la serie (1-based): una retrogradación repite el aspecto 3 o más veces.
  - L125 `+ int PassCount { get; }` — Pasadas de la serie dentro del rango buscado (1 si el aspecto no se repite).
  - L127 `~ CycleEvent WithPass(int pass, int passCount)`

### `src/Core/Cycles/CycleQuery.cs`  ·  ns `PolarisDelta.Core.Cycles`
- **`public sealed class CycleQuery`** — Parámetros de una búsqueda de ciclos: cuerpos en tránsito, puntos de referencia, aspectos y rango.
  - L20 `+ const double MaxSpanDays = 200 * 365.25` — Rango máximo admitido (días): 200 años.
  - L22 `+ CelestialBody[] TransitBodies { get; init; }`
  - L25 `+ CelestialBody[] NatalBodies { get; init; }` — Puntos natales de referencia; requieren NatalJulianDayUt.
  - L29 `+ ChartAngle[] NatalAngles { get; init; }` — Ángulos natales de referencia; requieren NatalJulianDayUt y NatalLocation.
  - L32 `+ double? NatalJulianDayUt { get; init; }` — Instante natal (día juliano UT) en que se calculan los puntos natales.
  - L35 `+ GeoLocation? NatalLocation { get; init; }` — Lugar de nacimiento, para el ASC y el MC natales.
  - L38 `+ IngressPoints Ingresses { get; init; }` — Comienzos de signo que se buscan como ingresiones de cada cuerpo en tránsito.
  - L41 `+ bool IncludeTransitPairs { get; init; }` — Incluye los ciclos entre los cuerpos en tránsito.
  - L43 `+ AspectType[] Aspects { get; init; }`
  - L46 `+ double StationOrb { get; init; }` — Orbe máximo (grados) de las estaciones que tocan un aspecto sin cruzarlo; 0 = no se buscan.
  - L49 `+ const double MaxStationOrb = 10` — Orbe de estaciones máximo admitido (grados).
  - L51 `+ double StartJd { get; init; }`
  - L53 `+ double EndJd { get; init; }`
  - L59 `+ ZodiacSettings Zodiac { get; init; }` — Zodiaco de las longitudes.
  - L62 `+ int IngressCount { get; }` — Número de comienzos de signo de Ingresses.
  - L65 `+ int AspectPairCount { get; }` — Pares que usan Aspects: tránsito → punto natal y entre tránsitos.
  - L75 `+ int PairCount { get; }` — Número de pares que recorrerá la búsqueda (incluye cada cuerpo con cada comienzo de signo).
  - L78 `+ string? Validate()` — Mensaje de error si la consulta no se puede ejecutar; null si es válida.
  - L101 `+ static int IngressCountOf(IngressPoints points)` — Número de comienzos de signo de cada modo de ingresión.
  - L109 `+ static ZodiacSign IngressSign(IngressPoints points, int index)` — Signo del comienzo index (0-based) de un modo de ingresión.
  - L113 `+ static int PhaseAngles(AspectType aspect, Span<double> destination)` — Ángulos de fase (grados) de un aspecto: la conjunción y la oposición tienen uno; el resto, dos.
  - L137 `- static bool HasDuplicates(CelestialBody[] bodies)`

### `src/Core/Cycles/CycleSearch.cs`  ·  ns `PolarisDelta.Core.Cycles`
- **`public sealed class CycleSearch`** — Búsqueda de los instantes exactos de aspecto entre cuerpos en tránsito y puntos fijos (cuerpos y ángulos nata…
  - L33 `+ const int MaxEvents = 50_000` — Máximo de eventos devueltos: si hay más, se devuelven los primeros en el tiempo.
  - L46 `+ CycleSearch(EphemerisService ephemeris)`
  - L55 `+ CycleSearchResult Run(CycleQuery query, CancellationToken cancellation = default, Action<double>? progress = null)`
  - L166 `- void FindRoots(Pair pair, double angle, double endJd, ZodiacSettings zodiac, double stationOrb, List<CycleEvent> output, List<CycleEvent> stations)`
  - L233 `- bool Refine(Pair pair, double angle, ZodiacSettings zodiac, double guess, double ta, double tb, out CycleEvent result)` — Newton protegido por bisección sobre la función real (Swiss Ephemeris).
  - L288 `- bool RefineStation(Pair pair, double angle, ZodiacSettings zodiac, double ta, double tb, double orb, out CycleEvent result)` — Estación de la fase en [ta, tb] (bisección sobre la velocidad relativa real); válida si se queda a menos de o…
  - L318 `- double Evaluate(Pair pair, double angle, ZodiacSettings zodiac, double t, out double lonA, out double speedA, out double lonB, out double speedB)`
  - L335 `- void Longitude(double jd, CelestialBody body, ZodiacSettings zodiac, out double lon, out double speed)`
  - L342 `- FixedTarget[] FixedTargets(CycleQuery query, ZodiacSettings zodiac)` — Referencias de longitud fija de la consulta, en el orden de la tabla y el mapa (acción puntual).
  - L373 `- static void GroupSeries(List<CycleEvent> events, bool bounded, ref int seriesCount, ref int repeated)` — Agrupa en series los cruces de un par y ángulo (ya ordenados) y numera sus pasadas.
  - L392 `~ static AspectType AspectOf(double phaseAngle)`
  - L402 `- static int CriticalPoints(double c3, double c2, double c1, Span<double> result)` — Extremos [0, 1] y puntos críticos del cúbico dentro de (0, 1), ordenados.
  - L434 `- static double Cubic(double c3, double c2, double c1, double c0, double s)`
  - L436 `- static double BisectCubic(double c3, double c2, double c1, double c0, double u, double v, double pu)`
- **`private sealed class Samples`** (anidado en `CycleSearch`) — Muestras equiespaciadas de longitud y velocidad de un cuerpo en el zodiaco de la búsqueda.
  - L459 `+ Samples(CelestialBody body, double start, double end)`
  - L470 `+ CelestialBody Body { get; }`
  - L471 `+ double Start { get; }`
  - L472 `+ double Step { get; }`
  - L473 `+ int Count { get; }`
  - L474 `+ double[] Lon { get; }`
  - L475 `+ double[] Speed { get; }`
  - L478 `+ double Evaluate(double jd, out double speed)` — Hermite cúbico (desenrollando 360° → 0°) en un instante cubierto.
- **`private readonly record struct FixedTarget( CycleTargetKind Kind, CelestialBody Body, ChartAngle Angle, ZodiacSign Sign, double Longitude)`** (anidado en `CycleSearch`) — Referencia de un par: tipo, identidad y longitud (si es fija) en el zodiaco de la búsqueda.
- **`private sealed class Pair`** (anidado en `CycleSearch`) — Par tránsito → referencia sobre la rejilla del cuerpo de paso más corto.
  - L495 `+ Pair(Samples a, Samples? b, FixedTarget target)`
  - L504 `+ Samples A { get; }`
  - L505 `+ Samples? B { get; }`
  - L507 `+ FixedTarget Target { get; }` — Referencia; su longitud solo vale si B es null (referencia fija).
  - L508 `+ Samples Grid { get; }`
  - L511 `+ bool Bounded { get; }` — Fase acotada: Sol, Mercurio y Venus entre sí nunca completan un ciclo de 360°.
  - L513 `+ void Phase(int k, out double phase, out double rate)`
  - L541 `- static bool IsInner(CelestialBody body)`

### `src/Core/Cycles/CycleSearchJob.cs`  ·  ns `PolarisDelta.Core.Cycles`
- **`public sealed class CycleSearchJob : IDisposable`** — Ejecuta CycleSearch en un hilo de fondo.
  - L21 `+ CycleSearchJob(EphemerisService ephemeris)`
  - L26 `+ CycleSearchState State { get; }`
  - L29 `+ double Progress { get; }` — Fracción completada de la búsqueda en curso [0, 1].
  - L32 `+ CycleSearchResult? Result { get; private set; }` — Resultado de la última búsqueda completada.
  - L35 `+ string? Error { get; private set; }` — Mensaje de la última búsqueda fallida.
  - L38 `+ void Start(CycleQuery query)` — Lanza una búsqueda; cancela la anterior si seguía en curso.
  - L52 `+ void Cancel()`
  - L60 `+ void Dispose()`
  - L62 `- void Execute(CycleQuery query, CancellationToken token, int generation)`
  - L87 `- void Finish(int generation, CycleSearchState state, CycleSearchResult? result, string? error)`
  - L95 `- void SetProgress(double value)`

### `src/Core/Cycles/CycleSearchResult.cs`  ·  ns `PolarisDelta.Core.Cycles`
- **`public sealed class CycleSearchResult`** — Resultado de CycleSearch.Run: eventos ordenados por instante y resumen.
  - L8 `~ CycleSearchResult(CycleQuery query, CycleEvent[] events, int seriesCount, int repeatedSeriesCount, double maxResidualArcsec, bool truncated, TimeSpan elapsed, int stationCount = 0)`
  - L21 `+ CycleQuery Query { get; }`
  - L24 `+ CycleEvent[] Events { get; }` — Eventos en orden cronológico.
  - L27 `+ int SeriesCount { get; }` — Series distintas (un aspecto con sus pasadas repetidas cuenta como una).
  - L30 `+ int RepeatedSeriesCount { get; }` — Series con más de una pasada (repetidas por retrogradación).
  - L33 `+ int StationCount { get; }` — Estaciones que tocan un aspecto sin cruzarlo entre los eventos devueltos.
  - L36 `+ double MaxResidualArcsec { get; }` — Mayor \|fase − ángulo\| de los cruces devueltos (sin las estaciones), en segundos de arco.
  - L42 `+ bool Truncated { get; }` — Había más de CycleSearch.MaxEvents eventos: se devuelven los primeros en el tiempo y SeriesCount cuenta todas…
  - L44 `+ TimeSpan Elapsed { get; }`

### `src/Core/Cycles/CycleSearchState.cs`  ·  ns `PolarisDelta.Core.Cycles`
- **`public enum CycleSearchState`** — Estado de una CycleSearchJob.
  - Idle, Running, Completed, Failed, Cancelled

### `src/Core/Cycles/CycleTargetKind.cs`  ·  ns `PolarisDelta.Core.Cycles`
- **`public enum CycleTargetKind`** — Tipo de punto de referencia de un evento de ciclo.
  - TransitBody, NatalBody, NatalAngle, SignIngress

### `src/Core/Cycles/IngressPoints.cs`  ·  ns `PolarisDelta.Core.Cycles`
- **`public enum IngressPoints`** — Comienzos de signo que se buscan como ingresiones.
  - None, Cardinal, AllSigns

### `src/Core/Cycles/MundaneCyclePreset.cs`  ·  ns `PolarisDelta.Core.Cycles`
- **`public sealed class MundaneCyclePreset`** — Selección predefinida de la vista Ciclos de Mundial: cuerpos entre los que se buscan los ciclos (todos los pa…
  - L12 `+ static readonly MundaneCyclePreset GreatConjunction` — Gran conjunción: Júpiter–Saturno, conjunción (~19,86 años).
  - L18 `+ static readonly MundaneCyclePreset SlowCycles` — Ciclos lentos: Júpiter a Plutón, conjunción, cuadratura y oposición.
  - L24 `+ static readonly MundaneCyclePreset Outer` — Transpersonales: Urano, Neptuno y Plutón con todos los aspectos mayores.
  - L30 `+ static readonly MundaneCyclePreset MarsToPluto` — Marte a Plutón: conjunciones y oposiciones.
  - L37 `+ static readonly MundaneCyclePreset CardinalIngresses` — Ingresiones cardinales del Sol (equinoccios y solsticios en tropical).
  - L42 `+ static readonly MundaneCyclePreset[] All` — Preselecciones en el orden en que se ofrecen.
  - L45 `- MundaneCyclePreset(string name, string description, CelestialBody[] bodies, AspectType[] aspects, IngressPoints ingresses = IngressPoints.None)`
  - L55 `+ string Name { get; }`
  - L57 `+ string Description { get; }`
  - L60 `+ CelestialBody[] Bodies { get; }` — Cuerpos (array compartido: no modificar).
  - L63 `+ AspectType[] Aspects { get; }` — Aspectos (array compartido: no modificar).
  - L66 `+ IngressPoints Ingresses { get; }` — Comienzos de signo que se buscan como ingresiones de cada cuerpo.
  - L70 `+ CycleQuery ToQuery(double startJd, double endJd, ZodiacSettings zodiac)` — Consulta de ciclos mundiales: todos los pares entre Bodies y sus ingresiones, sin puntos natales.

### `src/Core/Eclipses/Eclipse.cs`  ·  ns `PolarisDelta.Core.Eclipses`
- **`public readonly struct Eclipse`** — Eclipse global calculado con Swiss Ephemeris (swe_sol_eclipse_when_glob / swe_lun_eclipse_when).
  - L11 `~ Eclipse(EclipseKind kind, EclipseType type, bool central, double maximumJd, double beginJd, double endJd, double partialBeginJd, double partialEndJd, double totalBeginJd, double totalEndJd, double magnitude, double penumbralMagnitude, double maximumLatitude, double maximumLongitude, int sarosSeries, int sarosMember, double sunLongitude, double moonLongitude, double moonLatitude)`
  - L37 `+ EclipseKind Kind { get; }`
  - L39 `+ EclipseType Type { get; }`
  - L42 `+ bool IsCentral { get; }` — Solar: el eje de la sombra toca la Tierra (eclipse central).
  - L45 `+ double MaximumJd { get; }` — Máximo del eclipse (UT).
  - L49 `+ double BeginJd { get; }` — Primer contacto en la Tierra: solar, comienzo de la fase parcial en algún lugar; lunar, entrada en la penumbr…
  - L52 `+ double EndJd { get; }` — Último contacto (ver BeginJd).
  - L55 `+ double PartialBeginJd { get; }` — Lunar: entrada en la umbra (NaN si es penumbral).
  - L57 `+ double PartialEndJd { get; }`
  - L60 `+ double TotalBeginJd { get; }` — Comienzo de la totalidad (lunar) o de la fase central (solar); NaN si no la hay.
  - L62 `+ double TotalEndJd { get; }`
  - L65 `+ double Magnitude { get; }` — Solar: magnitud en el lugar del máximo.
  - L68 `+ double PenumbralMagnitude { get; }` — Lunar: magnitud penumbral.
  - L71 `+ double MaximumLatitude { get; }` — Solar: latitud geográfica del máximo (grados, norte positivo).
  - L74 `+ double MaximumLongitude { get; }` — Solar: longitud geográfica del máximo (grados, este positivo).
  - L77 `+ int SarosSeries { get; }` — Serie de Saros (0 si Swiss Ephemeris no la da).
  - L80 `+ int SarosMember { get; }` — Número del eclipse dentro de su serie de Saros.
  - L83 `+ double SunLongitude { get; }` — Longitud eclíptica del Sol en el máximo, en el zodiaco de la búsqueda.
  - L86 `+ double MoonLongitude { get; }` — Longitud eclíptica de la Luna en el máximo, en el zodiaco de la búsqueda.
  - L89 `+ double MoonLatitude { get; }` — Latitud eclíptica de la Luna en el máximo (grados): su distancia al nodo.

### `src/Core/Eclipses/EclipseKind.cs`  ·  ns `PolarisDelta.Core.Eclipses`
- **`public enum EclipseKind`**
  - Solar, Lunar

### `src/Core/Eclipses/EclipsePath.cs`  ·  ns `PolarisDelta.Core.Eclipses`
- **`public sealed class EclipsePath`** — Trayectoria de un eclipse solar sobre la Tierra: puntos de la línea central (swe_sol_eclipse_where) muestread…
  - L17 `+ const double DefaultStep = 1.0 / 1440.0` — Paso de muestreo por defecto (días): 1 minuto.
  - L20 `+ const double MaxChordKm = 10.0` — Distancia máxima entre dos puntos consecutivos de la línea (km).
  - L29 `- EclipsePath(Eclipse eclipse, double[] times, double[] latitudes, double[] longitudes, double[] diameters)`
  - L38 `+ Eclipse Eclipse { get; }`
  - L41 `+ int Count { get; }` — Puntos de la línea central (0 si el eclipse no es central).
  - L43 `+ ReadOnlySpan<double> Times { get; }`
  - L45 `+ ReadOnlySpan<double> Latitudes { get; }`
  - L48 `+ ReadOnlySpan<double> Longitudes { get; }` — Longitudes geográficas (−180°, 180°], positivas al este.
  - L51 `+ ReadOnlySpan<double> CoreDiametersKm { get; }` — Diámetro de la sombra central en cada punto (km, plano fundamental).
  - L56 `+ static EclipsePath Compute(EphemerisService ephemeris, in Eclipse eclipse, double step = DefaultStep)` — Calcula la línea central de eclipse (solar) con paso step días.
  - L109 `- static void Refine(EphemerisService ephemeris, in Sample a, in Sample b, List<Sample> points)` — Añade a points los puntos intermedios (en orden) entre a y b.
  - L121 `- static bool TrySample(EphemerisService ephemeris, double jd, out Sample sample)`
  - L135 `- static double Edge(EphemerisService ephemeris, double contact, double inside)` — Instante más cercano a contact, yendo hacia inside, en que la línea central existe (bisección hasta ~0,01 s).
  - L151 `- static bool IsCentral(EphemerisService ephemeris, double jd)`
  - L158 `+ bool TryInterpolate(double jd, out double latitude, out double longitude)` — Punto de la línea central en jd (interpolación lineal entre muestras, longitud desenrollada).
- **`private readonly record struct Sample(double Jd, double Latitude, double Longitude, double DiameterKm)`** (anidado en `EclipsePath`)

### `src/Core/Eclipses/EclipseSearch.cs`  ·  ns `PolarisDelta.Core.Eclipses`
- **`public sealed class EclipseSearch`** — Eclipses solares y lunares de un rango de fechas, en orden cronológico, con Swiss Ephemeris (swe_sol_eclipse_…
  - L18 `+ const double MaxSpanDays = 200 * 365.25` — Rango máximo admitido (días): 200 años (~460 eclipses de cada tipo).
  - L25 `+ EclipseSearch(EphemerisService ephemeris)`
  - L33 `+ Eclipse[] Find(double startJd, double endJd, bool solar, bool lunar, ZodiacSettings zodiac, CancellationToken cancellation = default)` — Eclipses con el máximo en [startJd, endJd].
  - L48 `- void Collect(EclipseKind kind, double startJd, double endJd, ZodiacSettings zodiac, List<Eclipse> output, CancellationToken cancellation)`
  - L73 `- Eclipse Build(EclipseKind kind, EclipseType type, bool central, ZodiacSettings zodiac)`
  - L92 `- double Time(int index)`

### `src/Core/Eclipses/EclipseType.cs`  ·  ns `PolarisDelta.Core.Eclipses`
- **`public enum EclipseType`** — Tipo de eclipse (el más fuerte que se da en algún lugar de la Tierra).
  - Total, Annular, Hybrid, Partial, Penumbral

### `src/Core/Ephemeris/Alcabitius.cs`  ·  ns `PolarisDelta.Core.Ephemeris`
- **`internal static class Alcabitius`** — Cúspides intermedias de Alcabitius cuando el semiarco diurno del Ascendente degenera: el semiarco (y el noctu…
  - L23 `+ static double DegenerateSemiArc(double latitude, double ascendant)` — Semiarco diurno (0° o 180°) al que Swiss Ephemeris C acota el caso degenerado: el del signo de −tan φ · tan δ.
  - L31 `+ static double Cusp(int house, double armc, double obliquity, double semiArc)` — Longitud tropical (grados) de la cúspide XI, XII, II o III para ese semiarco diurno.

### `src/Core/Ephemeris/CalculationOptions.cs`  ·  ns `PolarisDelta.Core.Ephemeris`
- **`public readonly struct CalculationOptions`** — Opciones de un cálculo de posición: zodiaco y, opcionalmente, observador topocéntrico.
  - L8 `+ CalculationOptions(ZodiacSettings zodiac, GeoLocation? topocentric = null)`
  - L14 `+ ZodiacSettings Zodiac { get; }`
  - L17 `+ GeoLocation? Topocentric { get; }` — Si tiene valor, posiciones topocéntricas para ese observador; si no, geocéntricas.
  - L19 `+ static CalculationOptions Geocentric(ZodiacSettings zodiac)`

### `src/Core/Ephemeris/EphemerisException.cs`  ·  ns `PolarisDelta.Core.Ephemeris`
- **`public sealed class EphemerisException : Exception`** — Error devuelto por Swiss Ephemeris (código de retorno negativo, fichero ausente, etc.).
  - L8 `+ EphemerisException(string message)`
  - L12 `+ EphemerisException(string message, Exception inner)`

### `src/Core/Ephemeris/EphemerisService.cs`  ·  ns `PolarisDelta.Core.Ephemeris`
- **`public sealed class EphemerisService : IDisposable`** — Único punto de contacto con Swiss Ephemeris.
  - L63 `+ EphemerisService(string ephemerisDirectory)`
  - L89 `- void PrepareFor(double jdUt)` — SwissEphNet 2.8 no libera los búferes de un cuerpo al pasar de un fichero .se1 a otro: si el nuevo tiene más…
  - L97 `- void Reopen()`
  - L106 `- void SetSiderealMode(int mode)`
  - L124 `- bool TryGetDefinition(Ayanamsa ayanamsa, out double t0, out double value)` — Ayanamsas cuya definición cambió en Swiss Ephemeris después de la versión 2.08 que porta SwissEphNet: instant…
  - L150 `- void PrepareAyanamsaStar(Ayanamsa ayanamsa)` — Las ayanamsas definidas por una estrella la buscan con swe_fixstar, que en SwissEphNet 2.8 tiene dos defectos…
  - L160 `- void CacheBuiltInStar(string name)`
  - L181 `- void SetTopocentric(in GeoLocation observer)`
  - L193 `- int Calc(double jdUt, int ipl, int flags, double[] xx, ref string serr)` — swe_calc_ut a salvo del defecto de SwissEphNet descrito en PrepareFor cuando una misma llamada cruza de fiche…
  - L232 `+ string EphemerisDirectory { get; }`
  - L235 `+ double JulianDay(int year, int month, int day, double hourUt)` — Día juliano para una fecha gregoriana y hora decimal en UT1 (swe_julday).
  - L249 `+ DateTime JulianDayUtToUtc(double jdUt)` — Inversa de UtcToJulianDayUt: instante UTC de un día juliano UT1 (swe_jdut1_to_utc), con resolución de 100 ns.…
  - L282 `+ double UtcToJulianDayUt(DateTime utc)` — Convierte un instante UTC a día juliano UT1 (swe_utc_to_jd, con segundos intercalares).
  - L302 `+ BodyPosition Calculate(double jdUt, CelestialBody body, in CalculationOptions options)` — Calcula la posición de un cuerpo; lanza EphemerisException si falla.
  - L313 `+ bool TryCalculate(double jdUt, CelestialBody body, in CalculationOptions options, out BodyPosition position, out string? error)` — Calcula longitud, latitud, distancia y velocidad eclípticas (tropicales o siderales) y la declinación.
  - L362 `~ bool TryCalculateTropicalSample(double jdUt, CelestialBody body, GeoLocation? topocentric, Span<double> ecliptic, Span<double> equatorial, out string? error)` — Muestra tropical completa para precálculo: ecliptic recibe lon, lat, dist y sus velocidades; equatorial, AR,…
  - L399 `~ bool TryCalculateLongitude(double jdUt, CelestialBody body, in ZodiacSettings zodiac, out double longitude, out double speed, out string? error)` — Solo longitud eclíptica geocéntrica y su velocidad (°/día) en el zodiaco pedido: una única llamada a swe_calc…
  - L432 `+ HouseCusps CalculateHouses(double jdUt, in GeoLocation location, HouseSystem system, in ZodiacSettings zodiac)` — Cúspides y ángulos con swe_houses_ex en el zodiaco pedido.
  - L442 `~ bool TryCalculateHouses(double jdUt, in GeoLocation location, HouseSystem system, in ZodiacSettings zodiac, out HouseCusps houses)` — Como CalculateHouses, pero devuelve false en vez de lanzar si no hay solución.
  - L500 `+ double TrueObliquity(double jdUt)` — Oblicuidad verdadera de la eclíptica de la fecha (grados; SE_ECL_NUT).
  - L522 `+ HouseCusps CalculateHousesFromArmc(double armc, double latitude, double obliquity, HouseSystem system, double ayanamsa = 0)` — Cúspides y ángulos a partir del ARMC (swe_houses_armc), para cartas que no tienen instante propio (ángulos pr…
  - L586 `- bool RefinePlacidus(double jdUt, double latitude, bool j2000Ecliptic)` — Recalcula las cúspides intermedias de Placidus en _cusps.
  - L608 `- bool HasMissingCusp()` — Alguna de las doce cúspides de _cusps no es un número.
  - L620 `- bool RefineAlcabitius(double jdUt, double latitude, bool j2000Ecliptic)` — Da las cúspides intermedias de Alcabitius en _cusps cuando SwissEphNet 2.8 las deja en NaN: en el polo el cos…
  - L645 `+ bool TryCalculateFixedStar(double jdUt, string starName, in ZodiacSettings zodiac, out FixedStarPosition position, out string? error)` — Posición de una estrella fija de sefstars.txt por nombre tradicional, por designación (,alTau) o por número d…
  - L710 `+ double SiderealTime(double jdUt)` — Tiempo sidéreo aparente de Greenwich (grados, 0–360) con swe_sidtime: incluye la ecuación de los equinoccios…
  - L720 `+ double GetAyanamsa(double jdUt, Ayanamsa ayanamsa)` — Valor de la ayanamsa (grados) para el instante.
  - L733 `- bool TryGetAyanamsa(double jdUt, Ayanamsa ayanamsa, out double value, out string? error)` — Ayanamsa del instante.
  - L751 `~ EclipseType NextSolarEclipse(double startJd, double[] tret, double[] geopos, double[] attr, out bool central)` — Próximo eclipse solar global desde startJd (swe_sol_eclipse_when_glob) y, en su máximo, lugar y atributos (sw…
  - L800 `~ EclipseType NextLunarEclipse(double startJd, double[] tret, double[] attr)` — Próximo eclipse lunar desde startJd (swe_lun_eclipse_when) y sus magnitudes en el máximo (swe_lun_eclipse_how…
  - L846 `+ bool TrySolarEclipseCenter(double jdUt, out double latitude, out double longitude, out bool central, out double coreDiameterKm)` — Punto de la línea central de un eclipse solar en el instante jdUt (swe_sol_eclipse_where): donde el eje de la…
  - L869 `- static void CheckEclipse(string function, int ret, string? serr)` — Error explícito si la función falla. serr no sirve para detectar la caída a Moshier: estas funciones dejan en…
  - L874 `+ void Dispose()`
  - L885 `- static bool CheckResult(CelestialBody body, int ret, string serr, double[] xx, out string? error)`
  - L914 `- static string Clean(string? serr)`
  - L917 `- void OnLoadFile(object? sender, LoadFileEventArgs e)`
  - L934 `- void ThrowIfDisposed()`
- **`private enum StarCache`** (anidado en `EphemerisService`) — De qué función es la última estrella que recuerda SwissEphNet (ver PrepareAyanamsaStar).
  - FixedStar, AyanamsaStar, Spica

### `src/Core/Ephemeris/Placidus.cs`  ·  ns `PolarisDelta.Core.Ephemeris`
- **`internal static class Placidus`** — Cúspides intermedias de Placidus por su definición: el punto de la eclíptica que ha recorrido un tercio (XI,…
  - L23 `+ static double EclipticLongitude(double rightAscension, double obliquity)` — Longitud eclíptica (grados) del punto de la eclíptica con esa ascensión recta.
  - L30 `+ static double Cusp(int house, double armc, double latitude, double obliquity)` — Longitud tropical (grados) de la cúspide XI, XII, II o III, fuera de los círculos polares.

### `src/Core/Ephemeris/SweCodes.cs`  ·  ns `PolarisDelta.Core.Ephemeris`
- **`internal static class SweCodes`** — Traducción de los tipos de Core a las constantes de Swiss Ephemeris.
  - L10 `+ static int BodyId(CelestialBody body)`
  - L30 `+ static char HouseSystemCode(HouseSystem system)`
  - L49 `+ static bool IsAnalytic(CelestialBody body)` — Cuerpos que Swiss Ephemeris calcula analíticamente: el resultado no lleva el bit SEFLG_SWIEPH aunque los fich…
  - L53 `+ static bool IsStarBased(Ayanamsa ayanamsa)` — Ayanamsas que Swiss Ephemeris define por la posición de una estrella (o del centro galáctico).

### `src/Core/Export/CsvTable.cs`  ·  ns `PolarisDelta.Core.Export`
- **`public sealed class CsvTable`** — Tabla CSV (RFC 4180): separador coma, fin de línea CRLF, campos entre comillas solo si contienen coma, comill…
  - L20 `+ CsvTable(params string[] header)`
  - L27 `+ int ColumnCount { get; }`
  - L29 `+ int RowCount { get; }`
  - L32 `+ void AddRow(params string[] fields)`
  - L42 `+ static string Number(double value)` — Número en ida y vuelta exacta con punto decimal; vacío si es NaN (dato que no existe).
  - L46 `+ static string Number(double value, int decimals)` — Número con decimals decimales y punto decimal; vacío si es NaN.
  - L49 `+ static string Number(long value)`
  - L51 `+ void WriteTo(TextWriter writer)`
  - L58 `+ override string ToString()`
  - L66 `+ void Save(string path)` — Guarda en path (UTF-8 con BOM), sustituyendo el fichero si existe.
  - L72 `- static void WriteLine(TextWriter writer, string[] fields)`
  - L83 `- static void WriteField(TextWriter writer, string field)`

### `src/Core/Geo/CountryEntry.cs`  ·  ns `PolarisDelta.Core.Geo`
- **`public readonly struct CountryEntry`** — País del catálogo: nombre en español y capital (índice en PlaceCatalog).
  - L6 `+ CountryEntry(string code, string name, int capitalIndex)`
  - L14 `+ string Code { get; }` — Código ISO 3166-1 alfa-2.
  - L17 `+ string Name { get; }` — Nombre en español (Unicode CLDR).
  - L20 `+ int CapitalIndex { get; }` — Índice de la capital en el catálogo, o −1 si no figura (se usa entonces la ciudad más poblada).

### `src/Core/Geo/OutlineKind.cs`  ·  ns `PolarisDelta.Core.Geo`
- **`public enum OutlineKind`** — Tipo de polilínea del contorno del mundo.
  - Coastline, Border

### `src/Core/Geo/PlaceCatalog.cs`  ·  ns `PolarisDelta.Core.Geo`
- **`public sealed class PlaceCatalog`** — Catálogo país–ciudad para los selectores de lugar: localidades pobladas de GeoNames con coordenadas y zona ho…
  - L48 `- PlaceCatalog(List<PlaceEntry> places, List<string> keys, List<string?> altKeys, List<(string Code, string Name, int CapitalGeonameId)> countries)`
  - L91 `+ int Count { get; }` — Número de núcleos de población.
  - L94 `+ ReadOnlySpan<CountryEntry> Countries { get; }` — Países ordenados alfabéticamente (español).
  - L96 `+ ref readonly PlaceEntry this[int index] { get; }`
  - L100 `+ static PlaceCatalog Load(Stream citiesGzip, Stream countriesTsv)` — Carga los ficheros del catálogo (ciudades comprimidas con gzip y países en texto).
  - L107 `+ static PlaceCatalog Load(IReadOnlyList<Stream> citiesGzip, Stream countriesTsv)` — Carga varios ficheros de ciudades en orden (el principal y los fragmentos cities-extra-N.tsv.gz): los índices…
  - L126 `+ static PlaceCatalog Parse(TextReader cities, TextReader countries)` — Lee el catálogo desde texto ya descomprimido (formato de tools/build_places.py).
  - L182 `- static List<(string Code, string Name, int CapitalGeonameId)> ReadCountries(TextReader countries)`
  - L206 `+ int PickNear(double latitude, double longitude, double radiusKm)` — Núcleo elegido al pulsar un mapa en (latitude, longitude): el más poblado a menos de radiusKm km o, si no hay…
  - L232 `+ static double DistanceKm(double lat1, double lon1, double lat2, double lon2)` — Distancia ortodrómica (km) sobre una esfera de 6371 km.
  - L243 `+ int IndexOfGeonameId(int geonameId)` — Índice del núcleo con ese identificador GeoNames, o −1.
  - L246 `+ int IndexOfCountry(string code)` — Índice del país (en Countries) con ese código ISO alfa-2, o −1.
  - L249 `+ string CountryName(string code)` — Nombre en español del país, o el propio código si no figura.
  - L256 `+ string Describe(int index)` — Texto de una ciudad para listas: «Nombre · País».
  - L269 `+ int Search(string query, Span<int> results)` — Busca núcleos de población por nombre, sin distinguir mayúsculas ni acentos («malaga» encuentra Málaga).
  - L342 `+ int SearchCountries(string query, Span<int> results)` — Busca países por nombre en español (sin acentos) o código ISO.
  - L372 `+ static string Normalize(ReadOnlySpan<char> text)` — Clave de búsqueda: minúsculas, sin diacríticos y con ligaduras latinas desplegadas (Málaga → malaga, Łódź → l…
  - L416 `- int TierOf(int index, string q, string altNeedle)`
- **`private sealed class RowLoader`** (anidado en `PlaceCatalog`) — Acumula filas de uno o varios ficheros de ciudades.
  - L145 `+ void Read(TextReader cities)`
  - L168 `+ PlaceCatalog Finish(TextReader countries)`
  - L174 `- string Share(string value)`

### `src/Core/Geo/PlaceEntry.cs`  ·  ns `PolarisDelta.Core.Geo`
- **`public readonly struct PlaceEntry`** — Núcleo de población del catálogo GeoNames: coordenadas WGS84 y zona horaria IANA.
  - L8 `+ PlaceEntry(int geonameId, string name, string countryCode, double latitude, double longitude, int population, string timeZoneId)`
  - L20 `+ int GeonameId { get; }`
  - L22 `+ string Name { get; }`
  - L25 `+ string CountryCode { get; }` — Código ISO 3166-1 alfa-2.
  - L28 `+ double Latitude { get; }` — Latitud en grados, norte positiva.
  - L31 `+ double Longitude { get; }` — Longitud en grados, este positiva.
  - L33 `+ int Population { get; }`
  - L36 `+ string TimeZoneId { get; }` — Identificador IANA, p. ej. Europe/Madrid.
  - L39 `+ GeoLocation Location { get; }` — Ubicación al nivel del mar (GeoNames no aporta altitud en este conjunto).

### `src/Core/Geo/WorldOutline.cs`  ·  ns `PolarisDelta.Core.Geo`
- **`public sealed class WorldOutline`** — Costas y fronteras terrestres del mundo (Natural Earth 1:50m, dominio público) como polilíneas de longitud y…
  - L21 `- WorldOutline(double[] longitudes, double[] latitudes, int[] starts, OutlineKind[] kinds)`
  - L30 `+ int LineCount { get; }` — Número de polilíneas.
  - L33 `+ int PointCount { get; }` — Número total de puntos.
  - L35 `+ OutlineKind KindOf(int line)`
  - L38 `+ ReadOnlySpan<double> Longitudes(int line)` — Longitudes (grados, este positivo) de los puntos de la polilínea.
  - L41 `+ ReadOnlySpan<double> Latitudes(int line)` — Latitudes (grados, norte positivo) de los puntos de la polilínea.
  - L43 `+ int Count(int line)`
  - L46 `+ static WorldOutline Load(Stream gzip)` — Carga el fichero comprimido con gzip.
  - L55 `+ static WorldOutline Parse(TextReader reader)` — Lee el formato de texto: C\|B TAB lon,lat lon,lat … por línea.

### `src/Core/Layout/AngularSpread.cs`  ·  ns `PolarisDelta.Core.Layout`
- **`public static class AngularSpread`** — Anti-solapamiento de glifos sobre un anillo: separa ángulos que quedan a menos de un hueco mínimo, conservand…
  - L17 `+ static void Spread(ReadOnlySpan<double> angles, double minGap, Span<double> result, Span<int> order)` — Escribe en result los ángulos de dibujo (grados) para angles.

### `src/Core/Modules/BirthData.cs`  ·  ns `PolarisDelta.Core.Modules`
- **`public readonly struct BirthData`** — Datos de nacimiento en hora civil local y zona IANA.
  - L9 `+ BirthData(DateTime localDateTime, string timeZoneId, GeoLocation location, AmbiguousTimePolicy ambiguity = AmbiguousTimePolicy.Reject)`
  - L19 `+ DateTime LocalDateTime { get; }`
  - L21 `+ string TimeZoneId { get; }`
  - L23 `+ GeoLocation Location { get; }`
  - L29 `+ AmbiguousTimePolicy Ambiguity { get; }` — Qué desfase usar si la hora se repite al salir del horario de verano (elegido por el usuario); con AmbiguousT…
  - L36 `+ DateTime ToUtc(AmbiguousTimePolicy? ambiguity = null)` — Instante UTC con las reglas reales (DST histórico) de la zona, o con la hora local media del lugar si la zona…

### `src/Core/Modules/Chart.cs`  ·  ns `PolarisDelta.Core.Modules`
- **`public sealed class Chart`** — Resultado completo de una carta.
  - L9 `~ Chart(ChartRequest request, double julianDayUt, ChartPoint[] points, HouseCusps? houses, Aspect[] aspects, double? partOfFortune, bool? isDayChart, FixedStarPosition[] fixedStars, FixedStarPosition[] royalStars, string[] unavailable)`
  - L25 `+ ChartRequest Request { get; }`
  - L27 `+ DateTime Utc { get; }`
  - L29 `+ double JulianDayUt { get; }`
  - L31 `+ ChartPoint[] Points { get; }`
  - L33 `+ HouseCusps? Houses { get; }`
  - L36 `+ Aspect[] Aspects { get; }` — Ordenados de menor a mayor orbe.
  - L38 `+ double? PartOfFortune { get; }`
  - L40 `+ bool? IsDayChart { get; }`
  - L42 `+ FixedStarPosition[] FixedStars { get; }`
  - L48 `+ FixedStarPosition[] RoyalStars { get; }` — Estrellas Reales de Persia en el orden de Stars.RoyalStars.Names (Aldebarán, Régulo, Antares, Fomalhaut); vac…
  - L51 `+ string[] Unavailable { get; }` — Cuerpos o estrellas que no se pudieron calcular, con el mensaje de Swiss Ephemeris.
  - L53 `+ bool TryGet(CelestialBody body, out ChartPoint point)`

### `src/Core/Modules/ChartCalculator.cs`  ·  ns `PolarisDelta.Core.Modules`
- **`public sealed class ChartCalculator`** — Construye cartas a partir de EphemerisService.
  - L16 `+ ChartCalculator(EphemerisService ephemeris)`
  - L21 `+ EphemerisService Ephemeris { get; }`
  - L23 `+ Chart Calculate(ChartRequest request)`
  - L33 `~ Chart Calculate(ChartRequest request, double jd)` — Carta en un día juliano UT dado, sin pasar por el calendario: ChartRequest.Utc solo queda como etiqueta.
  - L97 `+ static Aspect[] CrossAspects(Chart moving, Chart natal, AspectDefinition[]? definitions = null)` — Aspectos de los cuerpos de moving sobre los de natal.
  - L109 `- static Aspect[] FindAspects(ChartPoint[] points, CelestialBody[] aspectBodies, AspectDefinition[] definitions)`
  - L118 `- static Aspect[] SortByOrb(Aspect[] buffer, int count)`
  - L126 `- static BodyPosition[] Select(ChartPoint[] points, CelestialBody[] bodies)`
  - L139 `~ static bool TryFind(ReadOnlySpan<ChartPoint> points, CelestialBody body, out BodyPosition position)` — Busca la posición de body entre los puntos de una carta (búsqueda lineal).

### `src/Core/Modules/ChartPoint.cs`  ·  ns `PolarisDelta.Core.Modules`
- **`public readonly struct ChartPoint`** — Posición de un cuerpo en la carta y la casa en que cae (0 si la carta no tiene casas).
  - L8 `+ ChartPoint(in BodyPosition position, int house)`
  - L14 `+ BodyPosition Position { get; }`
  - L16 `+ int House { get; }`

### `src/Core/Modules/ChartRequest.cs`  ·  ns `PolarisDelta.Core.Modules`
- **`public sealed record ChartRequest`** — Parámetros de una carta.
  - L9 `+ ChartRequest(DateTime utc)`
  - L16 `+ DateTime Utc { get; }`
  - L18 `+ ZodiacSettings Zodiac { get; init; }`
  - L21 `+ GeoLocation? Location { get; init; }` — Lugar de la carta.
  - L24 `+ HouseSystem? HouseSystem { get; init; }` — Sistema de casas; requiere Location.
  - L27 `+ bool Topocentric { get; init; }` — Posiciones topocéntricas (paralaje para el observador en Location).
  - L29 `+ CelestialBody[] Bodies { get; init; }`
  - L32 `+ CelestialBody[] AspectBodies { get; init; }` — Subconjunto de Bodies entre los que se buscan aspectos.
  - L34 `+ AspectDefinition[] Aspects { get; init; }`
  - L37 `+ string[] FixedStars { get; init; }` — Estrellas fijas (nombres de sefstars.txt).
  - L40 `+ bool RoyalStars { get; init; }` — Incluye las cuatro Estrellas Reales de Persia (Stars.RoyalStars) en un apartado propio.

### `src/Core/Modules/LunarReturn.cs`  ·  ns `PolarisDelta.Core.Modules`
- **`public sealed class LunarReturn`** — Revolución lunar: carta del instante en que la Luna vuelve a su longitud natal (una cada ~27,3 días).
  - L6 `~ LunarReturn(Chart chart, int index, double natalMoonLongitude, double residualArcsec, bool relocated)`
  - L16 `+ Chart Chart { get; }` — Carta del instante del retorno, con casas propias en el lugar elegido y en el zodiaco de la natal.
  - L19 `+ int Index { get; }` — Número de la revolución: vueltas completas de la Luna desde el nacimiento (0 = el nacimiento).
  - L22 `+ double NatalMoonLongitude { get; }` — Longitud de la Luna natal (grados) a la que vuelve la Luna.
  - L25 `+ double ResidualArcsec { get; }` — Distancia de la Luna a su longitud natal en el instante hallado, en segundos de arco.
  - L28 `+ bool IsRelocated { get; }` — La carta se levantó para un lugar distinto del natal.
  - L30 `+ double JulianDayUt { get; }`

### `src/Core/Modules/PersonalModule.cs`  ·  ns `PolarisDelta.Core.Modules`
- **`public sealed class PersonalModule`** — Personal: carta natal, tránsitos sobre ella y revoluciones solar y lunar.
  - L16 `+ static readonly string[] DefaultFixedStars` — Estrellas fijas que se incluyen en la carta natal.
  - L32 `+ PersonalModule(ChartCalculator calculator)`
  - L37 `+ Chart Natal(in BirthData birth, HouseSystem houseSystem, ZodiacSettings zodiac, AmbiguousTimePolicy? ambiguity = null)`
  - L49 `+ SecondaryProgressions Progressions(Chart natal)` — Progresiones secundarias de natal (día por año; ángulos por arco solar).
  - L55 `+ Transits Transits(Chart natal, DateTime utc)` — Cielo en utc referido a la carta natal: posiciones geocéntricas en el mismo zodiaco, casa natal en que cae ca…
  - L79 `+ SolarReturn SolarReturn(Chart natal, int age, GeoLocation? location = null, HouseSystem? houseSystem = null)` — Revolución solar número age (años cumplidos) de natal: el Sol vuelve a su longitud natal en el zodiaco de la…
  - L109 `+ LunarReturn LunarReturn(Chart natal, int index, GeoLocation? location = null, HouseSystem? houseSystem = null)` — Revolución lunar número index de natal (vueltas completas de la Luna desde el nacimiento; 0 = el nacimiento):…
  - L132 `+ int LunarReturnIndexAt(Chart natal, double julianDayUt)` — Número de la revolución lunar en curso en julianDayUt: la última cuyo instante no es posterior (0 si el insta…
  - L156 `- static double LunarMonth(Chart natal)`
  - L159 `- Chart ReturnChart(Chart natal, double jd, GeoLocation place, HouseSystem system, out bool relocated)` — Carta de un retorno: el cielo del instante en el zodiaco y con los cuerpos y aspectos de la natal.

### `src/Core/Modules/PlaceModule.cs`  ·  ns `PolarisDelta.Core.Modules`
- **`public sealed class PlaceModule`** — Mundana — País y Ciudad: carta levantada para unas coordenadas reales.
  - L15 `+ PlaceModule(ChartCalculator calculator)`
  - L20 `+ Chart Country(DateTime utc, GeoLocation location, HouseSystem houseSystem, ZodiacSettings zodiac)`
  - L28 `+ Chart City(DateTime utc, GeoLocation location, HouseSystem houseSystem, ZodiacSettings zodiac)`

### `src/Core/Modules/SolarReturn.cs`  ·  ns `PolarisDelta.Core.Modules`
- **`public sealed class SolarReturn`** — Revolución solar: carta del instante en que el Sol vuelve a su longitud natal.
  - L8 `~ SolarReturn(Chart chart, int age, double natalSunLongitude, double residualArcsec, bool relocated)`
  - L18 `+ Chart Chart { get; }` — Carta del instante del retorno, con casas propias en el lugar elegido y en el zodiaco de la natal.
  - L21 `+ int Age { get; }` — Número de la revolución: años cumplidos (0 = el nacimiento).
  - L24 `+ double NatalSunLongitude { get; }` — Longitud del Sol natal (grados) a la que vuelve el Sol.
  - L27 `+ double ResidualArcsec { get; }` — Distancia del Sol a su longitud natal en el instante hallado, en segundos de arco.
  - L30 `+ bool IsRelocated { get; }` — La carta se levantó para un lugar distinto del natal.
  - L32 `+ double JulianDayUt { get; }`

### `src/Core/Modules/Transits.cs`  ·  ns `PolarisDelta.Core.Modules`
- **`public sealed class Transits`** — Tránsitos para un instante respecto a una carta natal.
  - L8 `~ Transits(Chart sky, ChartPoint[] pointsInNatalHouses, Aspect[] aspectsToNatal)`
  - L16 `+ Chart Sky { get; }` — Carta geocéntrica del instante (sin casas propias).
  - L19 `+ ChartPoint[] PointsInNatalHouses { get; }` — Posiciones del tránsito con la casa natal en la que caen.
  - L22 `+ Aspect[] AspectsToNatal { get; }` — Aspect.First = cuerpo en tránsito, Aspect.Second = cuerpo natal.

### `src/Core/Modules/WorldModule.cs`  ·  ns `PolarisDelta.Core.Modules`
- **`public sealed class WorldModule`** — Mundana — Mundial: posiciones geocéntricas y aspectos globales, sin lugar ni casas.
  - L11 `+ WorldModule(ChartCalculator calculator)`
  - L16 `+ Chart Snapshot(DateTime utc, ZodiacSettings zodiac)`

### `src/Core/Mundane/FoundationChart.cs`  ·  ns `PolarisDelta.Core.Mundane`
- **`public sealed class FoundationChart`** — Carta fundacional de la biblioteca de País: acontecimiento con fecha oficial documentada y lugar.
  - L15 `+ static readonly TimeSpan UnknownTimeNoon` — Hora de cálculo cuando la hora no consta: mediodía local medio.
  - L17 `+ FoundationChart(string key, string countryCode, DateOnly documentDate, bool julianCalendar, int geonameId, string placeName, double latitude, double longitude, string eventName, string document)`
  - L44 `+ string Key { get; }` — Clave estable (p. ej. «us-1776»).
  - L47 `+ string CountryCode { get; }` — ISO 3166-1 alfa-2.
  - L50 `+ DateOnly DocumentDate { get; }` — Fecha tal como figura en el documento (en JulianCalendar si procede).
  - L53 `+ bool JulianCalendar { get; }` — La fecha del documento está en calendario juliano.
  - L56 `+ DateOnly Date { get; }` — Fecha en el gregoriano proléptico (la que usa toda la aplicación).
  - L59 `+ int GeonameId { get; }` — Lugar en GeoNames (0 si no figura en el catálogo).
  - L61 `+ string PlaceName { get; }`
  - L63 `+ double Latitude { get; }`
  - L65 `+ double Longitude { get; }`
  - L67 `+ string EventName { get; }`
  - L70 `+ string Document { get; }` — Documento o acto que fija la fecha.
  - L73 `+ DateTime ToUtc()` — Instante de cálculo: mediodía de hora local media del lugar, en UTC.
  - L80 `+ SavedChart ToSavedChart()` — Carta para los cálculos de natal y tránsitos: hora local media (LMT) a mediodía, altitud 0. No se guarda en l…

### `src/Core/Mundane/FoundationLibrary.cs`  ·  ns `PolarisDelta.Core.Mundane`
- **`public sealed class FoundationLibrary`** — Biblioteca de cartas fundacionales (data/mundane/foundations.tsv): una línea por acontecimiento con clave, pa…
  - L18 `- FoundationLibrary(FoundationChart[] charts)`
  - L24 `+ IReadOnlyList<FoundationChart> All { get; }` — Todas las cartas, en el orden del fichero (cronológico).
  - L27 `+ static FoundationLibrary Load(TextReader reader)`
  - L66 `+ FoundationChart[] ForCountry(string countryCode)` — Cartas de un país (ISO alfa-2), en orden cronológico.
  - L76 `+ FoundationChart? Find(string key)` — Carta por clave, o null.

### `src/Core/Progressions/ProgressedChart.cs`  ·  ns `PolarisDelta.Core.Progressions`
- **`public sealed class ProgressedChart`** — Carta progresada secundaria para un instante: posiciones del día progresado y casas levantadas desde el medio…
  - L12 `~ ProgressedChart(Chart chart, in HouseCusps houses, double targetJulianDayUt, double solarArc, double obliquity)`
  - L22 `+ Chart Chart { get; }` — Posiciones y aspectos en el día progresado, en el zodiaco de la natal.
  - L25 `+ HouseCusps Houses { get; }` — Cúspides y ángulos progresados, en el zodiaco y el sistema de casas de la natal.
  - L28 `+ double TargetJulianDayUt { get; }` — Instante real (día juliano UT) para el que se progresa.
  - L31 `+ double ProgressedJulianDayUt { get; }` — Día progresado (día juliano UT): natal + (instante − natal) / año trópico.
  - L34 `+ double SolarArc { get; }` — Sol progresado − Sol natal (grados, −180 a 180), en el zodiaco de la natal.
  - L37 `+ double Obliquity { get; }` — Oblicuidad verdadera de la eclíptica (grados) en el día progresado, con la que se levantan las casas.

### `src/Core/Progressions/SecondaryProgressions.cs`  ·  ns `PolarisDelta.Core.Progressions`
- **`public sealed class SecondaryProgressions`** — Progresiones secundarias de una carta natal: un día de efemérides después del nacimiento por cada año trópico…
  - L22 `+ const double TropicalYear = 365.24219` — Año trópico medio (días): la clave «un día por año».
  - L25 `+ const double MinAgeYears = -4` — Años de vida (antes y después del nacimiento) que cubre la tabla de oblicuidad de TryApplyAngles.
  - L26 `+ const double MaxAgeYears = 160`
  - L40 `+ SecondaryProgressions(ChartCalculator calculator, Chart natal)`
  - L75 `+ Chart Natal { get; }`
  - L78 `+ double ProgressedJulianDay(double targetJulianDayUt)` — Día progresado (día juliano UT) que corresponde a un instante real.
  - L82 `+ double TargetJulianDay(double progressedJulianDayUt)` — Instante real (día juliano UT) al que corresponde un día progresado.
  - L87 `+ ProgressedChart Calculate(double targetJulianDayUt)` — Carta progresada para un instante real, con la efeméride en el día progresado.
  - L121 `+ bool TryApplyAngles(ChartFrame progressed)` — Bucle por frame: escribe en progressed (el cielo del día progresado, en el zodiaco de la natal) su ascendente…
  - L147 `~ bool TryObliquity(double jdUt, out double obliquity)` — Oblicuidad verdadera interpolada de la tabla (error < 0,01").
  - L163 `~ static double RightAscensionOfMidheaven(double longitude, double obliquity)` — Ascensión recta (grados) del punto de la eclíptica de longitud tropical longitude.
  - L170 `~ static double MidheavenOf(double armc, double obliquity)` — Longitud tropical (grados) del punto de la eclíptica que culmina con ese ARMC.
  - L180 `~ static double AscendantOf(double armc, double latitude, double obliquity)` — Ascendente tropical (grados) para un ARMC, una latitud y una oblicuidad: el punto de la eclíptica que cruza e…

### `src/Core/Returns/ReturnSearch.cs`  ·  ns `PolarisDelta.Core.Returns`
- **`public sealed class ReturnSearch`** — Instante en que el Sol o la Luna vuelven a una longitud eclíptica dada (revolución solar o lunar): raíz de lo…
  - L25 `+ ReturnSearch(EphemerisService ephemeris)`
  - L37 `+ double Find(CelestialBody body, double targetLongitude, in ZodiacSettings zodiac, double nearJulianDayUt, out double residualArcsec)` — Día juliano (UT) del cruce de body por targetLongitude más cercano a nearJulianDayUt, con posiciones geocéntr…
  - L67 `- double Offset(CelestialBody body, double target, in ZodiacSettings zodiac, double jd, out double speed)` — Distancia con signo (−180°, 180°] del cuerpo a la longitud buscada.

### `src/Core/Stars/FixedStarCatalog.cs`  ·  ns `PolarisDelta.Core.Stars`
- **`public sealed class FixedStarCatalog`** — Objetos del catálogo de estrellas fijas de Swiss Ephemeris (sefstars.txt): una entrada por designación, con s…
  - L18 `- FixedStarCatalog(FixedStarEntry[] entries, int recordCount)`
  - L50 `+ ReadOnlySpan<FixedStarEntry> Entries { get; }`
  - L52 `+ int Count { get; }`
  - L54 `+ FixedStarEntry this[int index] { get; }`
  - L57 `+ int RecordCount { get; }` — Registros válidos del fichero (con nombres repetidos): Swiss Ephemeris los numera desde 1.
  - L60 `+ int[] ByName { get; }` — Índices ordenados por nombre (o designación si no tiene), sin distinguir mayúsculas.
  - L63 `+ int[] ByMagnitude { get; }` — Índices de la más brillante a la más débil; los objetos sin magnitud al final.
  - L66 `+ int IndexOf(string nomenclature)` — Índice de la entrada con esa designación, o −1.
  - L70 `+ int IndexOfSwissName(string swissName)` — Índice de la entrada de un nombre devuelto por Swiss Ephemeris (Aldebaran,alTau), o −1.
  - L78 `+ static FixedStarCatalog Load(string path)`
  - L85 `+ static FixedStarCatalog Load(TextReader reader)`
  - L139 `- static double Number(string field, int lineNumber, string what)`
  - L145 `- static string SortName(in FixedStarEntry e)`

### `src/Core/Stars/FixedStarEntry.cs`  ·  ns `PolarisDelta.Core.Stars`
- **`public readonly struct FixedStarEntry`** — Un objeto de sefstars.txt (una designación; los nombres repetidos se reúnen en uno).
  - L6 `+ FixedStarEntry(string name, string nomenclature, string alternateNames, double magnitude, int royalIndex)`
  - L16 `+ string Name { get; }` — Primer nombre tradicional del fichero; vacío si solo tiene designación (p. ej. deAnd).
  - L19 `+ string Nomenclature { get; }` — Designación de sefstars.txt (Bayer o Flamsteed abreviada: alTau, 109Vir, M31).
  - L22 `+ string AlternateNames { get; }` — Otros nombres tradicionales con la misma designación, separados por «, » (p. ej. Rohini); vacío si no hay.
  - L25 `+ double Magnitude { get; }` — Magnitud visual V; double.NaN si el fichero no la da (999.99: galaxias, cúmulos, centros; o puntos de referen…
  - L28 `+ int RoyalIndex { get; }` — Índice en RoyalStars (0–3) o −1 si no es una de las cuatro Estrellas Reales.
  - L30 `+ bool IsRoyal { get; }`

### `src/Core/Stars/FixedStarSky.cs`  ·  ns `PolarisDelta.Core.Stars`
- **`public sealed class FixedStarSky`** — Posiciones aparentes de todos los objetos de un FixedStarCatalog en un instante y un zodiaco (swe_fixstar2_ut…
  - L22 `- FixedStarSky(FixedStarCatalog catalog, double julianDayUt, ZodiacSettings zodiac, double[] longitudes, double[] latitudes, double[] declinations, bool[] available, int[] byLongitude, string[] unavailable)`
  - L36 `+ FixedStarCatalog Catalog { get; }`
  - L38 `+ double JulianDayUt { get; }`
  - L40 `+ ZodiacSettings Zodiac { get; }`
  - L43 `+ ReadOnlySpan<double> Longitudes { get; }` — Longitud eclíptica (0–360°) en el zodiaco de la consulta, por índice del catálogo.
  - L46 `+ ReadOnlySpan<double> Latitudes { get; }` — Latitud eclíptica (grados).
  - L49 `+ ReadOnlySpan<double> Declinations { get; }` — Declinación ecuatorial de la fecha (grados).
  - L52 `+ ReadOnlySpan<bool> Available { get; }` — False si Swiss Ephemeris no devolvió el objeto (ver Unavailable).
  - L55 `+ int[] ByLongitude { get; }` — Índices disponibles ordenados por longitud (0° Aries → 360°).
  - L58 `+ string[] Unavailable { get; }` — Designaciones que no se pudieron calcular, con el mensaje de Swiss Ephemeris.
  - L66 `+ static FixedStarSky Compute(EphemerisService ephemeris, FixedStarCatalog catalog, double julianDayUt, ZodiacSettings zodiac, CancellationToken cancellation = default)` — Calcula todo el catálogo.

### `src/Core/Stars/FixedStarSkyWorker.cs`  ·  ns `PolarisDelta.Core.Stars`
- **`public sealed class FixedStarSkyWorker : IDisposable`** — Hilo de fondo que calcula FixedStarSky a petición.
  - L31 `+ FixedStarSkyWorker(EphemerisService ephemeris, FixedStarCatalog catalog)`
  - L39 `+ FixedStarCatalog Catalog { get; }`
  - L42 `+ bool IsBusy { get; }` — True mientras hay una petición pendiente o en cálculo.
  - L51 `+ string? LastError { get; }` — Error de la última consulta (la cadena se conserva hasta la siguiente con éxito); null si no hubo.
  - L60 `+ void Request(double julianDayUt, ZodiacSettings zodiac)` — Pide las posiciones en julianDayUt y zodiac.
  - L74 `+ bool TryTake(out FixedStarSky sky)` — Recoge el último resultado terminado (una sola vez).
  - L91 `+ FixedStarSky ComputeNow(double julianDayUt, ZodiacSettings zodiac)` — Calcula en el hilo que llama (capturas y pruebas).
  - L94 `+ void Dispose()`
  - L107 `- void Run()`

### `src/Core/Stars/RoyalStars.cs`  ·  ns `PolarisDelta.Core.Stars`
- **`public static class RoyalStars`** — Las cuatro Estrellas Reales de Persia: Aldebarán (α Tau), Régulo (α Leo), Antares (α Sco) y Fomalhaut (α PsA).
  - L13 `+ const int Count = 4` — Número de estrellas reales.
  - L16 `+ static readonly string[] Names` — Nombres tradicionales en sefstars.txt, en el orden Este, Norte, Oeste, Sur.
  - L19 `+ static readonly string[] Nomenclatures` — Designación de Bayer en sefstars.txt, en el mismo orden que Names.
  - L22 `+ static int IndexOfNomenclature(ReadOnlySpan<char> nomenclature)` — Índice (0–3) de la estrella real con esa designación de sefstars.txt; −1 si no lo es.
  - L36 `+ static int IndexOfSwissName(ReadOnlySpan<char> name)` — Índice (0–3) de la estrella real de un nombre devuelto por Swiss Ephemeris (Regulus,alLeo) o de una designaci…

### `src/Core/Stars/StarConjunction.cs`  ·  ns `PolarisDelta.Core.Stars`
- **`public static class StarConjunction`** — Conjunción de una estrella con los cuerpos de una carta.
  - L10 `+ const double DefaultOrb = 1.0` — Orbe por defecto de la conjunción con una estrella fija (grados).
  - L16 `+ static int Nearest(ReadOnlySpan<BodyPosition> bodies, double longitude, double maxOrb, out double orb)` — Índice del cuerpo de bodies más cercano en longitud a longitude si está a maxOrb grados o menos (orbe en orb)…

### `src/Core/Storage/ChartStoreException.cs`  ·  ns `PolarisDelta.Core.Storage`
- **`public sealed class ChartStoreException : Exception`** — Error de la base de datos de cartas (fichero ilegible, bloqueado, de otra versión…).
  - L8 `+ ChartStoreException(string message, Exception? inner = null)`

### `src/Core/Storage/NatalChartStore.cs`  ·  ns `PolarisDelta.Core.Storage`
- **`public sealed class NatalChartStore : IDisposable`** — Cartas natales guardadas en SQLite (por defecto UserDataPaths.ChartDatabasePath, <perfil>/PolarisDelta/CNatal…
  - L32 `+ NatalChartStore(string databasePath)`
  - L72 `+ string DatabasePath { get; }`
  - L76 `+ List<SavedChart> LoadAll()` — Todas las cartas, por nombre (sin distinguir mayúsculas) e id.
  - L99 `+ SavedChart Save(SavedChart chart)` — Guarda una carta nueva (o la actualiza si SavedChart.Id ≠ 0).
  - L114 `+ bool Delete(long id)`
  - L129 `+ void Dispose()`
  - L131 `- List<SavedChart> ReadAll()`
  - L157 `- SavedChart Write(SavedChart chart)`
  - L198 `- static AmbiguousTimePolicy DstChoice(int value)` — Columna dst_choice: 0 = sin elección, 1 = horario estándar, 2 = horario de verano.
  - L209 `- void Harden()` — Defensas para un fichero ajeno.
  - L220 `- void Migrate()`

### `src/Core/Storage/PrivateFiles.cs`  ·  ns `PolarisDelta.Core.Storage`
- **`internal static class PrivateFiles`** — Permisos de los ficheros con datos personales (cartas natales, ajustes).
  - L17 `+ static void CreateDirectory(string path)` — Crea la carpeta si no existe.
  - L26 `+ static void EnsureFile(string path)` — Crea el fichero vacío si no existe; si existe, retira el acceso de grupo y otros.

### `src/Core/Storage/SavedChart.cs`  ·  ns `PolarisDelta.Core.Storage`
- **`public readonly struct SavedChart`** — Carta natal guardada: nombre, hora civil local, zona IANA y lugar.
  - L13 `+ const int MaxNameLength = 120`
  - L15 `+ SavedChart(long id, string name, DateTime birthLocal, string timeZoneId, string placeName, string countryCode, double latitude, double longitude, double altitudeMeters, int geonameId, AmbiguousTimePolicy ambiguity = AmbiguousTimePolicy.Reject)`
  - L33 `+ long Id { get; }` — Clave en la base de datos; 0 si aún no se ha guardado.
  - L35 `+ string Name { get; }`
  - L38 `+ DateTime BirthLocal { get; }` — Fecha y hora civil del lugar de nacimiento (sin zona).
  - L40 `+ string TimeZoneId { get; }`
  - L43 `+ string PlaceName { get; }` — Texto del lugar tal como se muestra («Madrid · España» o coordenadas manuales).
  - L46 `+ string CountryCode { get; }` — ISO alfa-2, vacío si el lugar se introdujo a mano.
  - L48 `+ double Latitude { get; }`
  - L50 `+ double Longitude { get; }`
  - L52 `+ double AltitudeMeters { get; }`
  - L55 `+ int GeonameId { get; }` — Identificador GeoNames del lugar elegido en el catálogo; 0 si se introdujo a mano.
  - L61 `+ AmbiguousTimePolicy Ambiguity { get; }` — Elección del usuario para una hora que se repite al salir del horario de verano (estándar o verano); Ambiguou…
  - L63 `+ SavedChart WithId(long id)`
  - L66 `+ BirthData ToBirthData()`
  - L75 `+ string? Validate()` — Comprueba que la carta se puede calcular: nombre, coordenadas en rango, zona IANA existente y hora civil que…
  - L98 `~ string? ValidateFields()` — Solo los campos (nombre, coordenadas, fecha), sin consultar la zona horaria: los datos de zonas cambian de un…

### `src/Core/Storage/SettingsFile.cs`  ·  ns `PolarisDelta.Core.Storage`
- **`public sealed class SettingsFile`** — Fichero de ajustes de texto (clave="texto" o clave=entero dentro de una sección [ui]).
  - L20 `+ const int MaxBytes = 64 * 1024` — Tamaño máximo que se lee; el fichero real ocupa unos 100 bytes.
  - L28 `+ static SettingsFile Load(string path)` — Lee el fichero; vacío si no existe, no se puede leer o supera MaxBytes.
  - L44 `+ static SettingsFile Parse(TextReader reader)`
  - L71 `+ string GetText(string key, string fallback)`
  - L73 `+ long GetInteger(string key, long fallback)`
  - L76 `+ int GetInt32(string key, int fallback)` — Entero de 32 bits; fallback si falta o no cabe.
  - L80 `+ void Set(string key, string value)`
  - L87 `+ void Set(string key, long value)`
  - L89 `+ void WriteTo(TextWriter writer)`
  - L101 `+ void Save(string path)` — Guarda el fichero, con su carpeta si no existe, legible solo por su dueño.
  - L110 `- static bool IsPlainText(ReadOnlySpan<char> text)`

### `src/Core/Storage/UserDataPaths.cs`  ·  ns `PolarisDelta.Core.Storage`
- **`public static class UserDataPaths`** — Carpeta de datos del usuario: <perfil>/PolarisDelta, es decir C:\Users\Nombre\PolarisDelta en Windows, /Users…
  - L12 `+ const string FolderName = "PolarisDelta"`
  - L15 `+ const string ChartDatabaseFileName = "CNatales.db"` — Base de datos SQLite de cartas natales.
  - L18 `+ const string SettingsFileName = "settings.cfg"` — Ajustes de la interfaz (tema, últimos lugares y carta elegidos).
  - L22 `+ static string DataDirectory { get; }` — Carpeta de datos del usuario (no se crea aquí).
  - L36 `+ static string ChartDatabasePath { get; }`
  - L38 `+ static string SettingsPath { get; }`

### `src/Core/Timeline/AyanamsaSeries.cs`  ·  ns `PolarisDelta.Core.Timeline`
- **`internal sealed class AyanamsaSeries`** — Ayanamsa muestreada a paso diario con interpolación de Lagrange cúbica.
  - L16 `+ AyanamsaSeries(Ayanamsa ayanamsa, double spanDays)`
  - L22 `+ Ayanamsa Ayanamsa { get; }`
  - L24 `+ double Start { get; private set; }`
  - L26 `+ int Count { get; private set; }`
  - L28 `+ void Build(EphemerisService ephemeris, double start, double end)`
  - L38 `+ double Evaluate(double jd, out double rate)` — Ayanamsa (grados) y su variación (grados/día).

### `src/Core/Timeline/BodySeries.cs`  ·  ns `PolarisDelta.Core.Timeline`
- **`internal sealed class BodySeries`** — Muestras tropicales equiespaciadas de un cuerpo (valor y velocidad de longitud, latitud, distancia, declinaci…
  - L55 `+ BodySeries(CelestialBody body, double step, double spanDays)`
  - L69 `- static bool IsDeflected(CelestialBody body)` — Cuerpos a los que Swiss Ephemeris aplica la desviación de la luz junto al Sol y que pasan por detrás de él.
  - L73 `+ CelestialBody Body { get; }`
  - L75 `+ double Step { get; }`
  - L77 `+ int Capacity { get; }`
  - L79 `+ double Start { get; private set; }`
  - L81 `+ int Count { get; private set; }`
  - L83 `+ bool Available { get; private set; }`
  - L85 `+ string? Error { get; private set; }`
  - L92 `+ void Build(EphemerisService ephemeris, double start, double end, GeoLocation? topocentric)` — Muestrea [start, end] (con un paso de margen a cada lado).
  - L137 `- bool TrySample(EphemerisService ephemeris, double jd, GeoLocation? topocentric, out string? error)` — Deja en _ecliptic y _equatorial la muestra del instante, con las derivadas que se interpolan.
  - L141 `- void Store(double[] target, int o)`
  - L159 `- bool IsNearSun(EphemerisService ephemeris, double jd)` — La muestra recién calculada (_ecliptic) está tan cerca del Sol que el intervalo hay que afinarlo.
  - L171 `- bool TryNumericDerivatives(EphemerisService ephemeris, double jd, GeoLocation? topocentric, out string? error)`
  - L189 `+ bool Covers(double jd)`
  - L192 `- double[] Locate(double jd, out int a, out double s, out double h)` — Muestras, posición de la primera, fracción y paso del intervalo (normal o fino) que contiene el instante.
  - L215 `+ BodyPosition Evaluate(double jd)` — Posición tropical interpolada.
  - L232 `+ double EvaluateRightAscension(double jd)` — Ascensión recta tropical (de la fecha) interpolada, 0–360°.

### `src/Core/Timeline/ChartFrame.cs`  ·  ns `PolarisDelta.Core.Timeline`
- **`public sealed class ChartFrame`** — Estado de una carta en un instante, en buffers preasignados que se sobrescriben en cada frame (Zero-GC).
  - L23 `+ const int MaxBodies = 16` — Cuerpos por carta admitidos por defecto (y máximo de SkyTimelineOptions.Bodies).
  - L26 `+ const int MaxFixedStars = 8` — Estrellas fijas que puede llevar una carta copiada con CopyFrom.
  - L28 `+ ChartFrame(int bodyCapacity = MaxBodies, int aspectCapacity = 160)`
  - L38 `+ double JulianDayUt { get; internal set; }` — Instante (día juliano UT) de la carta.
  - L40 `+ ZodiacSettings Zodiac { get; internal set; }`
  - L43 `+ double AyanamsaValue { get; internal set; }` — Ayanamsa aplicada (0 en tropical).
  - L45 `+ int Count { get; private set; }`
  - L47 `+ ReadOnlySpan<BodyPosition> Positions { get; }`
  - L50 `+ ReadOnlySpan<int> HouseOfBody { get; }` — Casa (1–12) de cada posición; 0 si la carta no tiene casas de referencia.
  - L56 `+ bool HasEquatorial { get; private set; }` — True si el frame trae RightAscensions y SiderealTime (lo rellena SkyTimeline; una carta copiada con CopyFrom…
  - L59 `+ ReadOnlySpan<double> RightAscensions { get; }` — Ascensión recta de la fecha (grados, 0–360) de cada posición; no depende del zodiaco.
  - L62 `+ double SiderealTime { get; private set; }` — Tiempo sidéreo aparente de Greenwich (grados, 0–360).
  - L65 `+ bool IsTopocentric { get; private set; }` — Posiciones vistas desde un observador (paralaje) en lugar de desde el centro de la Tierra.
  - L67 `+ bool HasHouses { get; private set; }`
  - L70 `+ HouseCusps Houses { get; private set; }` — Válido solo si HasHouses.
  - L76 `+ bool HasProgressedAngles { get; private set; }` — True si el frame es un cielo progresado con ascendente y medio cielo propios (progresados por arco solar): no…
  - L79 `+ double ProgressedAscendant { get; private set; }` — Válido solo si HasProgressedAngles.
  - L82 `+ double ProgressedMidheaven { get; private set; }` — Válido solo si HasProgressedAngles.
  - L84 `+ int AspectCount { get; private set; }`
  - L87 `+ ReadOnlySpan<Aspect> Aspects { get; }` — Ordenados de menor a mayor orbe.
  - L89 `+ int FixedStarCount { get; private set; }`
  - L93 `+ ReadOnlySpan<FixedStarPosition> FixedStars { get; }` — Estrellas fijas de la carta (solo las copiadas con CopyFrom; el cielo en movimiento no las lleva).
  - L95 `+ int RoyalStarCount { get; private set; }`
  - L98 `+ ReadOnlySpan<FixedStarPosition> RoyalStars { get; }` — Estrellas Reales de Persia de la carta (solo las copiadas con CopyFrom).
  - L104 `+ bool TryGetFortune(out double longitude, out bool isDayChart)` — Parte de la Fortuna con las casas propias del frame (diurna ASC + Luna − Sol; nocturna ASC + Sol − Luna).
  - L122 `+ void CopyFrom(Chart chart, double ayanamsaValue = 0)` — Copia una carta calculada (acción puntual; no asigna). ayanamsaValue es informativo (la carta ya viene en su…
  - L154 `+ void CopyOver(Chart chart, ChartFrame natal, double ayanamsaValue = 0)` — Copia una carta fija como rueda exterior de una bi-rueda sobre natal (p. ej. una revolución solar sobre la na…
  - L166 `+ bool TryGet(CelestialBody body, out BodyPosition position)`
  - L181 `~ Span<BodyPosition> PositionBuffer { get; }`
  - L183 `~ Span<double> RightAscensionBuffer { get; }`
  - L185 `~ void SetCount(int count)`
  - L192 `~ void SetProgressedAngles(bool has, double ascendant, double midheaven)` — Ángulos progresados de Progressions.SecondaryProgressions.TryApplyAngles.
  - L199 `~ void SetEquatorial(bool hasEquatorial, double siderealTime, bool topocentric)`
  - L206 `~ void SetHouses(bool hasHouses, in HouseCusps houses)`
  - L213 `~ void AssignHouses(bool hasHouses, in HouseCusps reference)` — Asigna a cada posición la casa de reference (sus propias casas o las natales).
  - L220 `~ void ComputeAspectsWithin(ReadOnlySpan<CelestialBody> aspectBodies, ReadOnlySpan<AspectDefinition> definitions)` — Aspectos entre los cuerpos de aspectBodies de esta carta.
  - L229 `~ void ComputeAspectsTo(ChartFrame natal, ReadOnlySpan<CelestialBody> aspectBodies, ReadOnlySpan<AspectDefinition> definitions)` — Aspectos de esta carta (en movimiento) sobre natal.
  - L239 `- int Select(ReadOnlySpan<CelestialBody> bodies, Span<BodyPosition> destination)`
  - L251 `- static void SortByOrb(Span<Aspect> aspects)`

### `src/Core/Timeline/HouseSeries.cs`  ·  ns `PolarisDelta.Core.Timeline`
- **`internal sealed class HouseSeries`** — Cúspides y ángulos de un lugar muestreados cada SamplingSteps.Houses días, con interpolación de Lagrange cúbi…
  - L24 `+ HouseSeries(GeoLocation location, HouseSystem system, double spanDays, ZodiacSettings zodiac)`
  - L34 `+ GeoLocation Location { get; }`
  - L36 `+ HouseSystem System { get; }`
  - L38 `+ ZodiacSettings Zodiac { get; }`
  - L40 `+ double Start { get; private set; }`
  - L42 `+ int Count { get; private set; }`
  - L44 `+ void Build(EphemerisService ephemeris, double start, double end)`
  - L67 `+ bool TryEvaluate(double jd, double ayanamsa, out HouseCusps houses)` — Casas interpoladas restando ayanamsa (0 en tropical y si la serie ya es sideral).
  - L109 `- double Angle(int k, int field, double s)`

### `src/Core/Timeline/Interpolation.cs`  ·  ns `PolarisDelta.Core.Timeline`
- **`internal static class Interpolation`** — Interpoladores cúbicos sobre muestras equiespaciadas. s es la fracción [0, 1] dentro del intervalo y h el pas…
  - L13 `+ static double Hermite(double p0, double d0, double p1, double d1, double s, double h, out double derivative)` — Hermite cúbico con valores y derivadas en ambos extremos del intervalo.
  - L35 `+ static double Lagrange4(double ym1, double y0, double y1, double y2, double s, double h, out double derivative)` — Lagrange cúbico por cuatro muestras en los nodos −1, 0, 1, 2; evalúa en s ∈ [0, 1] (entre los nodos 0 y 1). E…

### `src/Core/Timeline/SamplingSteps.cs`  ·  ns `PolarisDelta.Core.Timeline`
- **`public static class SamplingSteps`** — Paso de muestreo (días) por cuerpo para que la interpolación de Hermite quede por debajo de ~0,1" frente a Sw…
  - L17 `+ const double Houses = 1.0 / 576.0` — Paso de las cúspides: 2,5 minutos (el ARMC avanza ~0,63° por muestra).
  - L20 `+ const double Ayanamsa = 1.0` — Paso de la ayanamsa (función suave: precesión + nutación).
  - L23 `+ const double SiderealTime = 1.0` — Paso del tiempo sidéreo de Greenwich (desenrollado: casi lineal más la nutación).
  - L25 `+ static double For(CelestialBody body, bool topocentric)`

### `src/Core/Timeline/SiderealTimeSeries.cs`  ·  ns `PolarisDelta.Core.Timeline`
- **`internal sealed class SiderealTimeSeries`** — Tiempo sidéreo aparente de Greenwich muestreado a paso diario y desenrollado (avanza ~360,9856° por día), con…
  - L19 `+ SiderealTimeSeries(double spanDays)`
  - L24 `+ double Start { get; private set; }`
  - L26 `+ int Count { get; private set; }`
  - L28 `+ void Build(EphemerisService ephemeris, double start, double end)`
  - L48 `+ double Evaluate(double jd)` — Tiempo sidéreo aparente de Greenwich (grados, 0–360).

### `src/Core/Timeline/SkyTimeline.cs`  ·  ns `PolarisDelta.Core.Timeline`
- **`public sealed class SkyTimeline`** — Ventana de posiciones precalculadas con Swiss Ephemeris para mover el tiempo sin llamar a la efeméride en cad…
  - L29 `+ SkyTimeline(EphemerisService ephemeris, SkyTimelineOptions options)`
  - L50 `+ SkyTimelineOptions Options { get; }`
  - L52 `+ bool IsBuilt { get; private set; }`
  - L54 `+ double CenterJd { get; private set; }`
  - L57 `+ double StartJd { get; private set; }` — Primer instante evaluable (día juliano UT).
  - L60 `+ double EndJd { get; private set; }` — Último instante evaluable (día juliano UT).
  - L63 `+ string[] Unavailable { get; private set; }` — Cuerpos que no se pudieron calcular en la última construcción, con el mensaje de error.
  - L66 `+ void Build(double centerJd)` — Recalcula la ventana alrededor de centerJd.
  - L73 `+ void Build(double centerJd, double halfSpanDays)` — Como Build(double), pero con una semiamplitud menor que la de las opciones (los buffers ya están dimensionado…
  - L99 `+ bool Covers(double jd)`
  - L106 `+ bool TryEvaluate(double jd, ZodiacMode mode, ChartFrame frame, ChartFrame? natal = null)` — Rellena frame para el instante jd. Sin asignaciones.

### `src/Core/Timeline/SkyTimelineOptions.cs`  ·  ns `PolarisDelta.Core.Timeline`
- **`public sealed record SkyTimelineOptions`** — Configuración de un SkyTimeline.
  - L10 `+ CelestialBody[] Bodies { get; init; }` — Cuerpos precalculados.
  - L13 `+ CelestialBody[] AspectBodies { get; init; }` — Subconjunto de Bodies entre los que se buscan aspectos.
  - L15 `+ AspectDefinition[] Aspects { get; init; }`
  - L18 `+ Ayanamsa Ayanamsa { get; init; }` — Ayanamsa disponible para el modo sideral (el modo se elige al evaluar, sin recalcular).
  - L21 `+ GeoLocation? HouseLocation { get; init; }` — Lugar de las casas; null = sin casas (Mundial).
  - L23 `+ HouseSystem HouseSystem { get; init; }`
  - L26 `+ GeoLocation? Topocentric { get; init; }` — Observador topocéntrico; null = geocéntrico.
  - L29 `+ double HalfSpanDays { get; init; }` — Semiamplitud de la ventana precalculada (días a cada lado del centro).
  - L31 `~ void Validate()`

### `src/Core/Timeline/StreamingSkyTimeline.cs`  ·  ns `PolarisDelta.Core.Timeline`
- **`public sealed class StreamingSkyTimeline : IDisposable`** — Doble búfer de SkyTimeline: mientras el tiempo avanza dentro de la ventana activa, un hilo de fondo precalcul…
  - L24 `+ const int FirstRetryDelayMs = 250` — Espera tras el primer fallo del precálculo; se duplica en cada fallo seguido hasta MaxRetryDelayMs.
  - L26 `+ const int MaxRetryDelayMs = 8000`
  - L40 `+ StreamingSkyTimeline(EphemerisService ephemeris, SkyTimelineOptions options)`
  - L48 `+ SkyTimelineOptions Options { get; }`
  - L51 `+ SkyTimeline Active { get; }` — Ventana activa (para consultar SkyTimeline.Unavailable, límites, etc.).
  - L54 `+ string? LastError { get; }` — Último error del hilo de fondo, si lo hubo (se borra al precalcular con éxito).
  - L60 `+ int ConsecutiveFailures { get; }` — Precálculos fallidos seguidos.
  - L63 `+ bool IsPrefetching { get; }` — True mientras se precalcula una ventana en segundo plano.
  - L69 `+ void BuildNow(double centerJd)` — Construye la ventana activa centrada en centerJd de forma síncrona (acción puntual del usuario: saltar a una…
  - L77 `+ void BuildNow(double centerJd, double quickHalfSpanDays)` — Como BuildNow(double), pero si quickHalfSpanDays es positiva y menor que la semiamplitud completa, solo esa v…
  - L99 `+ bool TryEvaluate(double jd, ZodiacMode mode, ChartFrame frame, ChartFrame? natal = null)` — Evalúa el instante en la ventana activa; si se acerca al borde, pide la siguiente en segundo plano y la adopt…
  - L137 `+ void Dispose()` — Detiene el hilo de fondo sin esperarlo: si está a mitad de un precálculo termina por su cuenta y libera sus r…
  - L144 `- static double Margin(SkyTimeline window, double jd)`
  - L146 `- void RequestPrefetch(double center)`
  - L155 `- void WorkerLoop()`

## src/Presentation/ (44 ficheros)

### `src/Presentation/About/AboutDialog.cs`  ·  ns `PolarisDelta.Presentation.About`
- **`public partial class AboutDialog : AcceptDialog`** — «Acerca de»: autoría, licencia, código fuente y atribución de los datos, con los textos completos de las lice…
  - L20 `+ override void _Ready()`
  - L53 `+ void Open()` — Abre la ventana por el resumen.
  - L59 `- Button Tab(HBoxContainer tabs, ButtonGroup group, string title, Func<string>? load)`
  - L82 `- static Control BuildSummary()`
  - L120 `- static void Heading(VBoxContainer rows, string text)`
  - L129 `- static void Paragraph(VBoxContainer rows, string text)`
  - L133 `- static void Link(VBoxContainer rows, string text, string url)` — Enlace que se abre en el navegador; el aviso muestra la dirección.

### `src/Presentation/About/LicenseTexts.cs`  ·  ns `PolarisDelta.Presentation.About`
- **`internal static class LicenseTexts`** — Textos de licencia que acompañan al programa.
  - L15 `+ static string Agpl()` — Licencia del programa (GNU AGPL versión 3).
  - L18 `+ static string SwissEphemeris()` — Avisos de Swiss Ephemeris (ficheros de ephe/) y de SwissEphNet, su adaptación a .NET.
  - L23 `+ static string Others()` — Godot y sus componentes (los da el propio motor), .NET, SQLite, SQLitePCLRaw, las fuentes de letra y Unicode…
  - L37 `- static string EngineComponents()`
  - L56 `- static string Section(string title, string body)`
  - L58 `- static string Read(string name)`

### `src/Presentation/AppFiles.cs`  ·  ns `PolarisDelta.Presentation`
- **`internal static class AppFiles`** — Carpetas de ficheros reales que acompañan a un ejecutable exportado (ephe, data): no van dentro del .pck porq…
  - L17 `+ static string Directory(string name)` — Ruta de la carpeta name del programa exportado: junto al ejecutable o, en una aplicación de macOS (.app), en…

### `src/Presentation/AppModule.cs`  ·  ns `PolarisDelta.Presentation`
- **`public enum AppModule`** — Módulos navegables de la aplicación.
  - World, Country, City, Natal, Transits, SolarReturn, Progressions

### `src/Presentation/AppSettings.cs`  ·  ns `PolarisDelta.Presentation`
- **`internal sealed class AppSettings`** — Preferencias de la interfaz en <perfil>/PolarisDelta/settings.cfg (junto a CNatales.db): tema, país, ciudad y…
  - L17 `- AppSettings(string? path)`
  - L19 `+ ThemeKind Theme { get; set; }`
  - L21 `+ string CountryCode { get; set; }`
  - L24 `+ int CityGeonameId { get; set; }` — Identificador GeoNames de la ciudad (Madrid por defecto).
  - L27 `+ long ChartId { get; set; }` — Última carta natal elegida (id en CNatales.db), 0 = ninguna.
  - L30 `+ string FoundationKey { get; set; }` — Carta fundacional elegida en País (clave de la biblioteca), vacía = cielo actual en la capital.
  - L32 `+ static AppSettings Load()`
  - L57 `+ void Save()`

### `src/Presentation/Charts/NatalChartDialog.cs`  ·  ns `PolarisDelta.Presentation.Charts`
- **`public partial class NatalChartDialog : ConfirmationDialog`** — Formulario de carta natal: nombre, fecha y hora civil, lugar (buscador del catálogo) y, editables, latitud, l…
  - L46 `+ event Action<SavedChart>? Submitted` — El usuario aceptó una carta válida.
  - L48 `+ override void _Ready()`
  - L116 `+ void SetCatalog(PlaceCatalog catalog)`
  - L123 `+ void Open(SavedChart? existing)` — Abre el formulario vacío (carta nueva) o con una carta existente.
  - L157 `+ void ShowError(string message)`
  - L163 `+ void Close()`
  - L165 `- void OnPlaceChosen(int index)`
  - L180 `- void OnCoordinatesEdited()` — Coordenadas corregidas a mano: el lugar deja de ser el del catálogo.
  - L187 `- void SetPlace(string name, int geonameId, string countryCode)`
  - L195 `- void OnConfirmed()`
  - L206 `- void Refresh()`
  - L233 `- bool TryBuild(out SavedChart chart, out string message)`
  - L304 `- static bool TryNumber(string text, out double value)` — Acepta punto o coma decimal.
  - L308 `- static string Number(double value, string format)`
  - L310 `- static LineEdit Field(GridContainer grid, string label, string placeholder)`
  - L323 `- static void AddLabel(GridContainer grid, string text)`

### `src/Presentation/Cycles/CycleMap2D.cs`  ·  ns `PolarisDelta.Presentation.Cycles`
- **`public partial class CycleMap2D : Control`** — Mapa de eventos: una fila por par (tránsito → referencia) y el tiempo en horizontal.
  - L47 `+ event Action<int>? EventChosen` — El usuario pulsó sobre un evento (índice en los eventos).
  - L49 `+ int DrawCount { get; private set; }`
  - L51 `+ override void _Ready()`
  - L61 `+ void SetResult(CycleSearchResult? result)` — Prepara filas y enlaces para un resultado.
  - L131 `+ void Select(int index)`
  - L138 `+ void SetCursor(double jd)` — Instante mostrado en la rueda (línea vertical).
  - L145 `+ override void _GuiInput(InputEvent @event)`
  - L171 `+ override void _Draw()`
  - L264 `- void DrawLegend()`
  - L280 `- void BuildTicks()`
  - L298 `- float RowHeight()`
  - L300 `- float X(double jd)`
  - L303 `- void Text(float x, float y, string text, Color color)`

### `src/Presentation/Cycles/CycleTable2D.cs`  ·  ns `PolarisDelta.Presentation.Cycles`
- **`public partial class CycleTable2D : Control`** — Tabla de eventos de ciclo dibujada en _Draw (rejilla monoespaciada, celdas no nodo): fecha UT, par y aspecto…
  - L50 `+ event Action<int>? RowChosen` — El usuario eligió una fila (índice en los eventos).
  - L52 `+ int DrawCount { get; private set; }`
  - L54 `+ override void _Ready()`
  - L73 `+ void SetEvents(CycleEvent[] events)`
  - L84 `+ void Select(int index)` — Marca la fila elegida y la hace visible.
  - L93 `+ void SetCurrent(int index)` — Primer evento posterior al instante mostrado (se marca en el margen).
  - L100 `+ override void _GuiInput(InputEvent @event)`
  - L138 `+ override void _Draw()`
  - L171 `- void DrawHeaders(float x, float y)`
  - L187 `- void DrawRow(in CycleEvent e, float x, float y, bool selected)`
  - L238 `- void Zodiacal(float x, float y, double longitude, Color color)`
  - L247 `- void Choose(int index)`
  - L254 `- bool ShowJd()` — La columna del día juliano solo se dibuja si cabe entera.
  - L256 `- int VisibleRows()`
  - L258 `- void ScrollTo(int first)`
  - L265 `- void OnScrolled(double value)`
  - L271 `- void OnResized()`
  - L277 `- void UpdateScrollBar()`
  - L288 `- void Label(float x, float y, string text, Color color)`
  - L291 `- void Chars(float x, float y, ReadOnlySpan<char> text, Color color)`

### `src/Presentation/Cycles/CycleText.cs`  ·  ns `PolarisDelta.Presentation.Cycles`
- **`internal static class CycleText`** — Textos cortos y fijos de la vista de ciclos (cadenas estáticas: se dibujan sin asignar).
  - L19 `+ static string Short(CelestialBody body)` — Nombre de 3 letras de un cuerpo.
  - L22 `+ static string TargetGlyph(CycleTargetKind kind, CelestialBody body, ChartAngle angle, ZodiacSign sign)` — Glifo de la referencia: cuerpo, «AC»/«MC» o signo que empieza.
  - L31 `+ static string TargetShort(CycleTargetKind kind, CelestialBody body, ChartAngle angle, ZodiacSign sign)` — Nombre corto de la referencia (3 letras; vacío en los ángulos, cuyo glifo ya es el nombre).
  - L40 `+ static string Pass(int pass, int count)` — "n/N" para pasadas de 1 a 9 sobre totales de 2 a 9; "—" si la serie no se repite.
  - L47 `- static string[] BuildPasses()`

### `src/Presentation/Cycles/CyclesPanel.cs`  ·  ns `PolarisDelta.Presentation.Cycles`
- **`public partial class CyclesPanel : VBoxContainer`** — Vista Ciclos de Tránsitos y de Mundial: selección de cuerpos en tránsito y puntos natales (del Sol a Plutón),…
  - L63 `[Export] + bool Mundane { get; set; }` — Ciclos mundiales: sin carta natal, todos los pares entre los cuerpos elegidos.
  - L66 `+ event Action<double>? EventChosen` — El usuario eligió un evento: instante exacto (día juliano UT) al que mover el tiempo.
  - L68 `+ int DrawCount { get; }`
  - L70 `+ override void _Ready()`
  - L161 `+ override void _ExitTree()`
  - L171 `+ void Configure(EphemerisService? ephemeris, double? natalJd, GeoLocation? natalLocation, ZodiacSettings zodiac, string chartName, double currentJd)` — Contexto de la búsqueda (acción del usuario).
  - L210 `+ void Poll(double currentJd)` — Por frame: estado de la búsqueda, cursor del mapa y evento siguiente.
  - L223 `+ void Redraw()`
  - L232 `~ void SearchNowForVerification(bool transitPairs)` — Búsqueda síncrona para la verificación por línea de comandos y las capturas.
  - L269 `~ void ChooseNextForVerification(double jd)` — Elige el primer evento posterior a jd (capturas por línea de comandos).
  - L277 `- void OnSearchPressed()`
  - L288 `- void StartSearch()`
  - L309 `- CycleQuery? BuildQuery(out string? error)`
  - L338 `- void OnStateChanged(CycleSearchState state)`
  - L359 `- void ShowResult(CycleSearchResult result)`
  - L384 `- void ShowError(string message)`
  - L390 `- void OnRowChosen(int index)`
  - L396 `- void OnMapChosen(int index)`
  - L402 `- CycleEvent[] EventsOrEmpty()`
  - L405 `~ CycleEvent[] Events { get; }` — Eventos del último resultado (para exportar); vacío si no hay búsqueda.
  - L408 `- int FirstAfter(double jd)` — Índice del primer evento en o después de jd (búsqueda binaria, sin asignar).
  - L425 `- HBoxContainer BodyRow(string label, Button[] buttons, CelestialBody firstSelected, out HBoxContainer row)`
  - L447 `- HBoxContainer PresetRow()` — Preselecciones de Mundial: marcan cuerpos y aspectos y lanzan la búsqueda.
  - L462 `- OptionButton IngressSelector()` — Selector de ingresiones de cada cuerpo elegido (id = IngressPoints).
  - L476 `- IngressPoints SelectedIngresses()`
  - L478 `- ChartAngle[] SelectedAngles()`
  - L486 `- static bool SameLocation(GeoLocation? a, GeoLocation? b)`
  - L490 `- void ApplyPreset(MundaneCyclePreset preset)`
  - L502 `- static Label RowLabel(string text)`
  - L505 `- static Button Toggle(string text, string tooltip, bool pressed)`
  - L515 `- static LineEdit DateField()`
  - L522 `- static void SetAll(Button[] buttons, bool pressed)`
  - L527 `- static CelestialBody[] Selected(Button[] buttons)`
  - L535 `- AspectType[] SelectedAspects()`
  - L543 `- static bool TryParseDate(string text, out double jd)`

### `src/Presentation/Eclipses/EclipseTable2D.cs`  ·  ns `PolarisDelta.Presentation.Eclipses`
- **`public partial class EclipseTable2D : Control`** — Tabla de eclipses dibujada en _Draw (rejilla monoespaciada, celdas no nodo): máximo (UT), tipo, magnitud (pen…
  - L48 `+ event Action<int>? RowChosen` — El usuario eligió una fila (índice en los eclipses).
  - L50 `+ int DrawCount { get; private set; }`
  - L52 `+ override void _Ready()`
  - L71 `+ void SetEclipses(Eclipse[] eclipses)`
  - L82 `+ void Select(int index)` — Marca la fila elegida y la hace visible.
  - L91 `+ void SetCurrent(int index)` — Primer eclipse posterior al instante mostrado (se marca en el margen).
  - L98 `+ override void _GuiInput(InputEvent @event)`
  - L136 `+ override void _Draw()`
  - L169 `- void DrawHeaders(float x, float y)`
  - L182 `- void DrawRow(in Eclipse e, float x, float y, bool selected)`
  - L221 `- static Color TypeColor(EclipseType type)`
  - L228 `- void Zodiacal(float x, float y, double longitude, Color color)`
  - L237 `- void Choose(int index)`
  - L244 `- bool ShowPlace()` — La columna del lugar del máximo solo se dibuja si cabe entera.
  - L246 `- int VisibleRows()`
  - L248 `- void ScrollTo(int first)`
  - L255 `- void OnScrolled(double value)`
  - L261 `- void OnResized()`
  - L267 `- void UpdateScrollBar()`
  - L278 `- void Label(float x, float y, string text, Color color)`
  - L281 `- void Chars(float x, float y, ReadOnlySpan<char> text, Color color)`

### `src/Presentation/Eclipses/EclipseText.cs`  ·  ns `PolarisDelta.Presentation.Eclipses`
- **`internal static class EclipseText`** — Textos de la vista de eclipses (cadenas estáticas o escritas en un buffer: se dibujan sin asignar).
  - L10 `+ static string Type(EclipseType type)`
  - L20 `+ static int WritePlace(double latitude, double longitude, Span<char> destination)` — «64.7S 087.1E»: latitud y longitud geográficas con un decimal (~10 km; el detalle da dos).

### `src/Presentation/Eclipses/EclipsesPanel.cs`  ·  ns `PolarisDelta.Presentation.Eclipses`
- **`public partial class EclipsesPanel : VBoxContainer`** — Vista Eclipses de Mundial: eclipses solares y lunares de un rango de fechas (EclipseSearch) en una tabla (Ecl…
  - L43 `~ Eclipse[] Results { get; }` — Eclipses del último resultado (para exportar).
  - L50 `+ event Action<double>? EclipseChosen` — El usuario eligió un eclipse: instante del máximo (día juliano UT).
  - L52 `+ int DrawCount { get; }`
  - L54 `+ override void _Ready()`
  - L99 `+ override void _ExitTree()`
  - L108 `+ void Configure(EphemerisService? ephemeris, ZodiacSettings zodiac, double currentJd)` — Contexto (acción del usuario).
  - L128 `+ void Poll(double currentJd)` — Por frame: recoge el resultado de la búsqueda y marca el eclipse siguiente.
  - L134 `+ void Redraw()`
  - L137 `~ void SearchNowForVerification()` — Búsqueda síncrona para la verificación por línea de comandos y las capturas.
  - L157 `~ void ChooseNextForVerification(double jd)` — Elige el primer eclipse posterior a jd (capturas por línea de comandos).
  - L165 `- void OnSearchPressed()`
  - L176 `- void StartSearch()`
  - L210 `- void OnSearchFinished()`
  - L230 `- void ShowResult(Eclipse[] eclipses, double seconds)`
  - L248 `- void ShowError(string message)`
  - L254 `- void OnRowChosen(int index)`
  - L262 `- static string Detail(in Eclipse e)` — Contactos del eclipse elegido (acción del usuario: asigna).
  - L285 `- static string Clock(double jd)`
  - L292 `- bool TryReadRange(out double start, out double end, out string? error)`
  - L306 `- int FirstAfter(double jd)`
  - L321 `- static Button Toggle(string text, string tooltip)`
  - L326 `- static LineEdit DateField()`
  - L333 `- static bool TryParseDate(string text, out double jd)`

### `src/Presentation/EphemerisHost.cs`  ·  ns `PolarisDelta.Presentation`
- **`public partial class EphemerisHost : Node`** — Autoload que posee la única instancia de EphemerisService: la crea al arrancar (swe_set_ephe_path) y la liber…
  - L15 `+ static EphemerisService? Service { get; private set; }`
  - L17 `+ static ChartCalculator? Calculator { get; private set; }`
  - L20 `+ static string? InitializationError { get; private set; }` — Mensaje de error si la inicialización falló (carpeta ephe/ ausente, etc.).
  - L22 `+ override void _EnterTree()`
  - L39 `+ override void _ExitTree()`
  - L46 `- static string ResolveEphemerisDirectory()`

### `src/Presentation/Export/CsvExport.cs`  ·  ns `PolarisDelta.Presentation.Export`
- **`internal static class CsvExport`** — Contenido de las vistas en tablas CSV (CsvTable): carta (posiciones, Fortuna, cúspides, estrellas y aspectos…
  - L21 `+ static CsvTable Chart(ChartFrame frame, ChartFrame? natal)`
  - L100 `+ static CsvTable Stars(FixedStarSky sky, ReadOnlySpan<int> rows, ChartFrame? frame, ChartFrame? natal, FixedStarSky? birthSky)` — Lista de estrellas fijas en el orden y con los filtros de la vista: nombres, magnitud, posición y conjunción…
  - L133 `- static void ConjunctionCells(ChartFrame? chart, double longitude, out string body, out string orb)`
  - L144 `+ static CsvTable Cycles(CycleEvent[] events)`
  - L163 `+ static CsvTable Eclipses(Eclipse[] eclipses)`
  - L182 `- static void AddPoint(CsvTable t, string section, string name, double longitude)`
  - L187 `- static string Target(CycleEvent e)`
  - L196 `- static string InSign(double longitude)` — Posición dentro del signo con segundos: 15°23'28".
  - L203 `- static string DateUt(double jd)`

### `src/Presentation/GcVerifier.cs`  ·  ns `PolarisDelta.Presentation`
- **`internal sealed class GcVerifier`** — Verificación Zero-GC dentro de Godot (-- --verify-gc): recorre los módulos reproduciendo y arrastrando el tie…
  - L63 `+ void Start(MainView view)`
  - L69 `+ void BeginFrame()`
  - L119 `+ void CountStall()`
  - L124 `+ void EndFrame()`
  - L128 `- void Setup(int segment)`
  - L222 `- void Finish()`

### `src/Presentation/GeoData.cs`  ·  ns `PolarisDelta.Presentation`
- **`internal static class GeoData`** — Lectura de los ficheros de data/ (geo/, mundane/): desde res://data/ (editor o .pck si el filtro de exportaci…
  - L14 `+ static byte[] ReadBytes(string name)`
  - L17 `+ static byte[]? TryReadBytes(string name)`
  - L27 `+ static byte[] ReadDataBytes(string relativePath)`
  - L38 `- static string ExternalPath(string relativePath)`

### `src/Presentation/MainView.Progressions.cs`  ·  ns `PolarisDelta.Presentation`
- **`public partial class MainView`** — Módulo «Progresiones»: bi-rueda con la natal dentro y, fuera, el cielo del día progresado (un día de efemérid…
  - L20 `- double SkyJd()` — Instante en que se evalúa el cielo: el día progresado en Progresiones y el mostrado en el resto.
  - L24 `- string? PrepareProgressions()` — Prepara las progresiones de _natal (ya calculada).

### `src/Presentation/MainView.SolarReturn.cs`  ·  ns `PolarisDelta.Presentation`
- **`public partial class MainView`** — Módulo «Revoluciones»: carta fija del instante en que el Sol vuelve a su longitud natal en el año elegido (re…
  - L43 `- static bool IsFixed(AppModule module)` — Carta fija: el tiempo no corre (Natal y Revolución solar).
  - L46 `- static bool IsPersonal(AppModule module)` — Módulos que trabajan sobre la carta natal elegida.
  - L52 `- void SetupSolarReturn()`
  - L104 `- void SetReturnYear(int year)`
  - L110 `- void SetReturnLunar(bool lunar)`
  - L119 `- void UpdateReturnKind()` — Rótulos y ayudas de los controles según sea la revolución solar o la lunar.
  - L131 `- void StepReturn(int direction)` — Revolución anterior o siguiente: un año en la solar, una vuelta de la Luna en la lunar.
  - L146 `- void SubmitLunarDate(string text)` — Fecha escrita (AAAA-MM-DD, en la hora civil del lugar): se muestra la revolución lunar en curso al acabar ese…
  - L175 `- string? RecalculateLunarReturn()` — Calcula la revolución lunar en curso en el instante elegido sobre _natal (ya calculada) y la deja en _returnF…
  - L202 `- void ShowReturnChart(ChartCalculator calculator, Chart chart)` — Copia la carta de la revolución a _returnFrame (sola o sobre la natal) y anota su hora civil.
  - L216 `- string? RecalculateSolarReturn()` — Calcula la revolución solar del año elegido sobre _natal (ya calculada) y la deja en _returnFrame.
  - L248 `- string ReturnLocalText(DateTime utc)` — Instante de la revolución en la hora civil del lugar donde se levanta (con segundos).
  - L263 `- TimeSpan ReturnOffset(DateTime utc)` — Desfase de la hora civil del lugar donde se levanta la revolución en ese instante (0 si la zona no existe).
  - L279 `- static string Seconds(DateTime instant)`
  - L282 `- static DateTime UtcSecond(double jd)` — Instante UTC de un JD al segundo, con el mismo redondeo que la cabecera de la tabla.
  - L288 `- string ReturnPlaceName()`
  - L290 `- string SolarReturnTitle()`
  - L296 `- string SolarReturnStatus()`
  - L310 `~ void VerifySolarReturn(int year, bool overNatal)` — Revolución solar de un año, sola o sobre la natal (verificación y capturas).
  - L322 `~ void VerifyLunarReturn(bool overNatal)` — Revolución lunar en curso en el instante mostrado, sola o sobre la natal (verificación y capturas).

### `src/Presentation/MainView.cs`  ·  ns `PolarisDelta.Presentation`
- **`public partial class MainView : Control`** — Escena raíz: navegación entre Mundana (Mundial / País / Ciudad) y Personal (Natal / Tránsitos / Revolución so…
  - L55 `~ const int SpeedHour = 2` — Índices de SpeedDaysPerSecond con nombre (velocidad inicial y verificación).
  - L56 `~ const int SpeedDay = 4`
  - L57 `~ const int SpeedWeek = 5`
  - L58 `~ const int SpeedMonth = 6`
  - L189 `+ override void _Ready()`
  - L314 `+ override void _Process(double delta)`
  - L389 `+ override void _ExitTree()`
  - L400 `~ void SetModule(AppModule module)`
  - L457 `- static double QuickSpan(SkyTimelineOptions options)`
  - L460 `- void SetZodiacMode(ZodiacMode mode)`
  - L478 `- void SetAyanamsa(Ayanamsa ayanamsa)`
  - L485 `- void SetHouseSystem(HouseSystem system)`
  - L492 `- string? RecalculateNatal()`
  - L512 `- void JumpToNow()`
  - L518 `- void JumpToInput()`
  - L551 `- void JumpTo(double jd)`
  - L564 `- void Step(double days)`
  - L577 `- void TogglePlay(double direction)` — «▶» y «◀»: reproducen hacia delante o hacia atrás; el botón del sentido en marcha pausa y el otro invierte.
  - L587 `- void UpdatePlayButtons()`
  - L593 `- void SetSpeed(int index)`
  - L600 `- void OnScrub(double offsetDays)` — Arrastre del deslizador: se ejecuta por frame mientras se arrastra (sin asignaciones).
  - L605 `- void UpdateDateInput()`
  - L627 `- string ZoneDescription()` — Texto de la zona del campo de fecha: «hora civil de Europe/Madrid» u «hora local media del lugar».
  - L632 `- double ZoneLongitude()` — Longitud (grados este) del lugar cuya hora civil usa el módulo; solo importa con la zona «LMT».
  - L645 `- void ResolveLocalZone()` — Resuelve la zona horaria del módulo (acción del usuario): hora local media como desfase fijo (longitud × 240…
  - L673 `- double LocalOffsetAt(DateTime utc)` — Desfase UTC (segundos) de la zona del módulo en un instante; NaN si no hay zona.
  - L680 `- double LocalOffsetAt(double jd)`
  - L693 `- void RefreshLocalOffset()` — Bucle por frame: vuelve a pedir el desfase a la zona cuando el instante mostrado se ha movido más de una hora…
  - L708 `+ override void _UnhandledKeyInput(InputEvent @event)` — Atajos de la carta.
  - L764 `- static double ArrowStep(InputEventKey key)`
  - L768 `- void SetupShortcutHints()` — Añade el atajo de teclado a los avisos de los botones.
  - L790 `- void Hint(string path, string text, string shortcut)`
  - L795 `- void SetupThemeButtons()`
  - L808 `- void SetTheme(ThemeKind kind, bool persist)`
  - L831 `- void SetupExport()`
  - L856 `- async Task ExportAsync(int kind)` — Prepara el contenido (la imagen se toma dos frames después, ya sin el menú) y pide el fichero.
  - L876 `- void OpenExportDialog(string fileName, string filter)`
  - L893 `- void OnExportFileSelected(string path)`
  - L926 `- Core.Export.CsvTable CurrentCsv()` — Tabla de la vista visible: eventos de Ciclos, eclipses o la carta (posiciones, cúspides, aspectos…).
  - L936 `- string ModuleSlug(AppModule module)`
  - L947 `- string ViewSlug()`
  - L953 `- void SetupAbout()`
  - L962 `- void SetupPlacesAndCharts()`
  - L1028 `- async Task LoadCatalogAsync()`
  - L1050 `- void OnCatalogLoaded(PlaceCatalog catalog)`
  - L1067 `- void OnCountryChosen(int index)`
  - L1076 `- void OnCityChosen(int index)`
  - L1086 `- bool ApplyCountry(int index)`
  - L1099 `- bool ApplyCity(int index)`
  - L1109 `- void LoadFoundations()` — Biblioteca de cartas fundacionales (data/mundane/foundations.tsv), una vez al arrancar.
  - L1126 `- void RefreshFoundations(string countryCode)` — Rellena el selector con las cartas del país y elige la guardada en ajustes si es de ese país.
  - L1154 `- void SelectFoundation(int id)`
  - L1163 `- static string FoundationDate(FoundationChart c)` — Fecha gregoriana y, si el documento usa el calendario juliano, también la suya.
  - L1174 `- bool IsBiWheel(AppModule module)` — Bi-rueda (carta fija + cielo en movimiento): Tránsitos, y País con carta fundacional.
  - L1178 `- void ReloadCharts(long preferredId)` — Relee las cartas guardadas y selecciona preferredId si existe.
  - L1219 `- void SelectChart(long id)`
  - L1235 `- void OnChartSubmitted(SavedChart chart)`
  - L1264 `- void DeleteSelectedChart()`
  - L1284 `- void UpdateContextBar()` — Muestra en la barra de contexto los controles del módulo activo.
  - L1321 `- SkyTimelineOptions OptionsFor(AppModule module)`
  - L1343 `- string TitleFor(AppModule module)`
  - L1359 `- string StatusFor(AppModule module)`
  - L1383 `- string ZoneFor(AppModule module)`
  - L1392 `- string BirthLocalText()`
  - L1396 `- string SampleHint()`
  - L1402 `- ZodiacSettings CurrentZodiac()`
  - L1405 `- static string ModuleNode(AppModule module)`
  - L1416 `- void BindModule(string path, AppModule module, ButtonGroup group)`
  - L1424 `- static void SetEnabled(Control control, bool enabled)`
  - L1440 `- void ShowError(string message)`
  - L1446 `- void SetStatusColor(bool error)`
  - L1452 `- void Redraw()`
  - L1460 `- void SetupCyclesView()`
  - L1499 `- void SetCyclesView(bool show)` — Elige «Carta» o «Ciclos» en el módulo activo (cada módulo recuerda su vista).
  - L1525 `- void ShowEclipsesView()` — Vista «Eclipses» de Mundial.
  - L1539 `- void ShowStarsView()` — Vista «Estrellas»: todas las estrellas fijas del catálogo en el instante de la carta.
  - L1548 `- double ChartJd()` — Instante que representa la carta mostrada: el de la natal en Natal y el del retorno en Revolución solar (el t…
  - L1557 `- double StarsJd()` — Instante del cielo que se lista (y de la lista de estrellas): el de la carta, salvo en Progresiones, donde es…
  - L1560 `- void ShowMapView()` — Vista «Mapa» de Ciudad: carga el contorno del mundo la primera vez (acción del usuario).
  - L1586 `- void StartAstroMap()` — Precálculo geocéntrico (Sol a Plutón, ±60 días) para las líneas de astrocartografía del instante; la carta de…
  - L1609 `- void RefreshEclipsePath()` — Eclipse solar con máximo a ±15 días del instante (el más cercano) y su línea central para el mapa.
  - L1656 `- void StopAstroMap()`
  - L1668 `- void OnMapClicked(double latitude, double longitude, double degreesPerPixel)` — Clic en el mapa: la ciudad pasa a ser el núcleo más poblado a menos de ~12 px (o el más cercano).
  - L1682 `- CyclesPanel? ActiveCycles()` — Panel de ciclos visible en el módulo activo; null si se muestra la carta.
  - L1694 `- void UpdateCyclesView()` — Muestra la tabla de la carta o la vista Ciclos del módulo y le pasa la natal (Tránsitos) y el zodiaco vigente…
  - L1731 `- void OnCycleEventChosen(double jd)` — Evento elegido en la tabla o el mapa de ciclos: la bi-rueda salta a ese instante.
  - L1739 `- void ParseCommandLine()`
  - L1858 `- void SaveCsvForVerification()`
  - L1873 `- void SaveScreenshot()`
  - L1882 `~ void VerifySetModule(AppModule module)`
  - L1884 `~ void VerifySetZodiac(ZodiacMode mode)`
  - L1886 `~ void VerifyPlay(int speedIndex)`
  - L1893 `~ void VerifyPause()`
  - L1896 `~ double VerifyWheelMicroseconds { get; }` — Tiempo de dibujo acumulado (µs) de la rueda y de la tabla, para GcVerifier.
  - L1898 `~ double VerifyTableMicroseconds { get; }`
  - L1900 `~ int VerifyBackdropDraws { get; }`
  - L1902 `~ void VerifyScrub(double offsetDays)`
  - L1905 `~ void VerifyCycles(bool transitPairs)` — Vista Ciclos del módulo activo (Tránsitos o Mundial) con una búsqueda síncrona.
  - L1912 `~ void VerifyFoundation(string key)` — Elige una carta fundacional por clave (cambia el país de la lista; no se guarda en ajustes).
  - L1921 `~ void VerifyEclipses()` — Vista Eclipses de Mundial con una búsqueda síncrona.
  - L1930 `~ void VerifyMap()` — Vista Mapa de Ciudad.
  - L1941 `~ void VerifyStars()` — Vista Estrellas del módulo activo con las posiciones calculadas de forma síncrona.
  - L1948 `~ bool VerifyStarsAtShownInstant()` — True si la vista Estrellas muestra las posiciones del instante actual (verificación).
  - L1951 `~ int DrawCount { get; }`

### `src/Presentation/Map/AstroMapOverlay2D.cs`  ·  ns `PolarisDelta.Presentation.Map`
- **`public partial class AstroMapOverlay2D : Control`** — Capa dinámica de WorldMap2D: líneas de astrocartografía del instante (MC, IC, ascendente y descendente de cad…
  - L59 `+ bool ShowHorizon { get; set; }` — Dibujar las líneas del horizonte (ascendente y descendente).
  - L62 `+ bool ShowMeridian { get; set; }` — Dibujar las líneas del meridiano (MC e IC).
  - L65 `+ bool ShowLocalSpace { get; set; }` — Dibujar el Espacio Local (círculos máximos desde la ciudad en la dirección de cada cuerpo).
  - L68 `+ bool ShowEclipse { get; set; }` — Dibujar la línea central del eclipse solar (si hay uno cargado).
  - L70 `+ int DrawCount { get; private set; }`
  - L72 `~ void Attach(WorldMap2D map)`
  - L88 `+ bool IsEnabled(CelestialBody body)`
  - L90 `+ void SetEnabled(CelestialBody body, bool enabled)`
  - L97 `+ void SetLines(AstroMapLines? lines)` — Líneas a dibujar (las recalcula quien las posee; aquí solo se leen).
  - L104 `+ void SetEclipsePath(EclipsePath? path, string label)` — Eclipse solar a dibujar (acción puntual: reserva el array de la línea).
  - L114 `~ void SetHover(bool inside, double latitude, double longitude)` — Texto de la posición bajo el puntero (sin asignar); con longitud 0 se oculta.
  - L135 `+ override void _Draw()`
  - L233 `- void DrawEclipse(Rect2 area)` — Línea central, lugar del máximo, rótulo y, durante la fase central, el punto de la sombra.
  - L261 `- void Project(ReadOnlySpan<double> lat, ReadOnlySpan<double> lon, Vector2[] points, out Vector2 label)` — Proyecta una curva a pares de puntos para DrawMultiline, partiendo en ±180° los tramos que cruzan el antimeri…
  - L295 `- bool TryPlace(Rect2 rect)` — Reserva el rectángulo si no pisa ningún rótulo ya colocado.
  - L310 `- void MeridianLabel(Rect2 area, float x, bool top, string glyph, string angle, Color color)` — Rótulo de una línea vertical (MC arriba, IC abajo): junto al borde del marco y, si ese sitio está ocupado por…
  - L329 `- void CurveLabel(Rect2 area, ReadOnlySpan<double> lat, ReadOnlySpan<double> lon, Vector2 offset, string glyph, string angle, Color color)` — Rótulo de una curva de horizonte: recorre sus puntos desde el más cercano al centro vertical del marco hacia…
  - L362 `- Vector2 Point(double longitude, double latitude)`
  - L364 `- void Label(Vector2 topLeft, string glyph, string angle, Color color)`
  - L372 `- void Legend(Rect2 area, Color mc, Color ic, Color asc, Color dsc)`
  - L390 `- void LegendItem(ref float x, float y, Color color, float width, string text)`

### `src/Presentation/Map/WorldMap2D.cs`  ·  ns `PolarisDelta.Presentation.Map`
- **`public partial class WorldMap2D : Control`** — Mapa del mundo vectorial en proyección equirectangular (longitud −180°…180°, latitud −90°…90°, relación 2:1):…
  - L61 `+ event Action<double, double, double>? PlaceClicked` — Clic en el mapa: latitud y longitud geográficas (grados) y grados por píxel en ese momento.
  - L63 `+ int DrawCount { get; }`
  - L66 `~ Rect2 Area { get; }` — Marco del mapa (relación 2:1) en coordenadas del control; con aumento, lo que sale de él se tapa.
  - L69 `+ double Zoom { get; }` — Aumento de la vista (1 = mapa entero).
  - L75 `+ void SetView(double zoom, double centerLatitude, double centerLongitude)` — Fija la vista: aumento (1–32) y centro geográfico, ajustado para que el mapa siga llenando el marco.
  - L88 `- void ZoomAt(Vector2 anchor, double factor)` — Amplía o reduce dejando fijo el punto geográfico que está bajo anchor.
  - L99 `- void PanBy(Vector2 pixels)`
  - L106 `+ override void _Ready()`
  - L129 `+ void SetLines(AstroMapLines? lines)` — Líneas de astrocartografía a dibujar (null las oculta).
  - L132 `+ void SetEclipsePath(Core.Eclipses.EclipsePath? path, string label)` — Eclipse solar cuya trayectoria se dibuja (null lo quita).
  - L135 `+ void ShowLocalSpace(bool on)` — Muestra u oculta el Espacio Local (como su botón).
  - L138 `+ void Redraw()` — Redibuja la capa base y la superpuesta (cambio de tema).
  - L147 `- HBoxContainer BuildToolbar()` — Barra de líneas: un botón por cuerpo (Sol a Plutón), las familias AC/DC y MC/IC, Espacio Local y eclipse.
  - L203 `- static Button ViewButton(string text, string tooltip, Action pressed)`
  - L216 `- static Button FamilyButton(string text, string tooltip, Action<bool> toggled)`
  - L231 `+ void SetOutline(WorldOutline outline)` — Contorno a dibujar (acción puntual: proyecta todas las polilíneas).
  - L239 `+ void SetPlace(double latitude, double longitude, string name)` — Lugar marcado en el mapa.
  - L248 `+ override void _GuiInput(InputEvent @event)`
  - L301 `+ override void _Draw()`
  - L355 `~ static void DrawFrameMask(CanvasItem canvas, Rect2 area, Vector2 size)` — Tapa con el color del panel lo dibujado fuera del marco (con aumento, costas y líneas lo desbordan).
  - L364 `- void OnResized()`
  - L371 `- void Project()` — Rectángulo 2:1 centrado y polilíneas proyectadas (acción puntual).
  - L393 `~ float X(double longitude)`
  - L396 `~ float Y(double latitude)`
  - L399 `- void ToGeo(Vector2 p, out double latitude, out double longitude)`

### `src/Presentation/Places/PlaceCatalogLoader.cs`  ·  ns `PolarisDelta.Presentation.Places`
- **`internal static class PlaceCatalogLoader`** — Carga PlaceCatalog desde data/geo/ (GeoData) en dos fases: primero el fichero principal (~490 000 localidades…
  - L23 `+ static Task<PlaceCatalog> LoadAsync()` — Catálogo con el fichero principal.
  - L26 `+ static Task<PlaceCatalog?> LoadFullAsync()` — Catálogo completo (principal y fragmentos), o null si no hay fragmentos.
  - L28 `- static Task<PlaceCatalog?> LoadFiles(bool includeExtras)`

### `src/Presentation/Places/PlacePicker.cs`  ·  ns `PolarisDelta.Presentation.Places`
- **`public partial class PlacePicker : LineEdit`** — Desplegable con búsqueda sobre el PlaceCatalog: se escribe en el campo y aparece la lista de coincidencias (s…
  - L40 `+ event Action<int>? PlaceChosen` — Ciudad elegida: índice en el catálogo.
  - L43 `+ event Action<int>? CountryChosen` — País elegido: índice en PlaceCatalog.Countries.
  - L45 `[Export] + PlacePickerMode Mode { get; set; }`
  - L47 `+ override void _Ready()`
  - L78 `+ void SetCatalog(PlaceCatalog catalog)` — Activa la búsqueda cuando el catálogo termina de cargarse.
  - L92 `+ void ShowValue(string text)` — Muestra un valor ya elegido sin abrir la lista.
  - L98 `+ override void _GuiInput(InputEvent @event)`
  - L126 `- void OnTextChanged(string text)`
  - L149 `- void LoadRows(int count)` — Crea hasta count filas más de los resultados ya calculados.
  - L172 `- void OnListScrolled(double value)` — Al acercarse al final de las filas creadas, añade la página siguiente.
  - L179 `- void OpenDropdown()`
  - L194 `- void CloseDropdown()`
  - L201 `- void MoveHighlight(int delta)`
  - L212 `- void ChooseHighlighted()`
  - L219 `- void Choose(int row)`
  - L237 `- void SetTextNoSearch(string text)`

### `src/Presentation/Places/PlacePickerMode.cs`  ·  ns `PolarisDelta.Presentation.Places`
- **`public enum PlacePickerMode`** — Qué elige un PlacePicker.
  - City, Country

### `src/Presentation/Selection/BodyRef.cs`  ·  ns `PolarisDelta.Presentation.Selection`
- **`public readonly record struct BodyRef(CelestialBody Body, bool Fixed)`** — Cuerpo señalado en la rueda o la tabla.
  - L13 `+ bool Touches(in Aspect aspect, bool biWheel)` — True si el aspecto toca este cuerpo.

### `src/Presentation/Selection/ChartSelection.cs`  ·  ns `PolarisDelta.Presentation.Selection`
- **`public sealed class ChartSelection`** — Cuerpo bajo el puntero y cuerpo fijado con un clic, compartidos por la rueda y la tabla para que una resalte…
  - L12 `+ BodyRef? Hovered { get; private set; }` — Cuerpo bajo el puntero (rueda o fila de la tabla).
  - L15 `+ BodyRef? Pinned { get; private set; }` — Cuerpo fijado con un clic; se conserva al apartar el puntero.
  - L18 `+ BodyRef? Active { get; }` — El que se resalta: el señalado y, si no hay, el fijado.
  - L20 `+ event Action? Changed`
  - L22 `+ void SetHovered(BodyRef? body)`
  - L30 `+ void TogglePinned(BodyRef? body)` — Clic: fija el cuerpo; sobre el ya fijado (o en vacío) lo suelta.
  - L38 `+ void Clear()`

### `src/Presentation/Stars/StarSortOrder.cs`  ·  ns `PolarisDelta.Presentation.Stars`
- **`public enum StarSortOrder`** — Orden de la lista de estrellas fijas.
  - Longitude, Magnitude, Name

### `src/Presentation/Stars/StarTable2D.cs`  ·  ns `PolarisDelta.Presentation.Stars`
- **`public partial class StarTable2D : Control`** — Lista de todas las estrellas fijas de sefstars.txt dibujada en _Draw (rejilla monoespaciada, celdas no nodo):…
  - L81 `+ event Action<int>? StarChosen` — El usuario eligió una estrella (índice del catálogo).
  - L83 `+ int DrawCount { get; private set; }`
  - L86 `~ ReadOnlySpan<int> Rows { get; }` — Filas que pasan el filtro (para la exportación).
  - L88 `+ override void _Ready()`
  - L108 `+ void SetCatalog(FixedStarCatalog catalog)` — Catálogo (acción puntual: prepara nombres, designaciones y buffers).
  - L138 `+ void SetSky(FixedStarSky sky)` — Posiciones nuevas (sin asignaciones).
  - L148 `+ void SetBirthSky(FixedStarSky? sky)` — Posiciones de las estrellas en el instante de la natal (bi-rueda): dan la conjunción natal propiamente dicha,…
  - L155 `+ void SetCharts(ChartFrame? frame, ChartFrame? natal)` — Carta de la vista y natal de referencia (bi-rueda) con las que se buscan conjunciones.
  - L162 `+ void SetOrder(StarSortOrder order)`
  - L168 `+ void SetConjunctionsOnly(bool value)`
  - L175 `+ void SetTextFilter(bool[]? matches)` — Filtro de texto por índice del catálogo; null = todas.
  - L182 `+ void Update(double currentJd)` — Por frame: rehace orden, filtro y conjunciones si cambió algo.
  - L205 `- void Rebuild()`
  - L250 `+ override void _GuiInput(InputEvent @event)`
  - L289 `+ override void _Draw()`
  - L324 `- void DrawSummary(float x, float y)` — Cuántas filas, cuántas en conjunción e instante de las posiciones (en ámbar si no es el mostrado).
  - L347 `- void DrawHeaders(float x, float y)`
  - L369 `- void DrawRow(FixedStarSky sky, int i, float x, float y, bool selected)`
  - L416 `- void Conjunction(float x, float y, CelestialBody body, double orb, Color color)` — Glifo del cuerpo y orbe en minutos y segundos (orbe < 1°): «☉ 12'34"».
  - L429 `- int Shift()` — Desplazamiento de las columnas en bi-rueda (sin designación).
  - L431 `- int SelectedRow()`
  - L438 `- void Choose(int row)`
  - L447 `- int VisibleRows()`
  - L449 `- void ScrollTo(int first)`
  - L456 `- void OnScrolled(double value)`
  - L462 `- void OnResized()`
  - L469 `- void UpdateScrollBar()` — Sin asignaciones (propiedades numéricas de la barra).
  - L481 `- static string Fit(string text, int width)`
  - L483 `- void Label(float x, float y, string text, Color color)`
  - L486 `- void Chars(float x, float y, ReadOnlySpan<char> text, Color color)`

### `src/Presentation/Stars/StarsPanel.cs`  ·  ns `PolarisDelta.Presentation.Stars`
- **`public partial class StarsPanel : VBoxContainer`** — Vista «Estrellas»: todas las estrellas fijas del catálogo de Swiss Ephemeris (sefstars.txt) con su posición e…
  - L54 `+ int DrawCount { get; }`
  - L57 `~ FixedStarSky? Sky { get; }` — Posiciones mostradas (para exportar); null hasta el primer cálculo.
  - L60 `~ FixedStarSky? BirthSky { get; }` — Posiciones en el instante natal (bi-rueda); null si no hay natal o aún no se han calculado.
  - L63 `~ ReadOnlySpan<int> Rows { get; }` — Índices del catálogo de las filas visibles con el orden y los filtros actuales (para exportar).
  - L65 `+ override void _Ready()`
  - L112 `+ override void _ExitTree()`
  - L124 `+ void Configure(EphemerisService? ephemeris, ZodiacSettings zodiac, ChartFrame? frame, ChartFrame? natal)` — Contexto (acción del usuario): carga el catálogo la primera vez, y fija el zodiaco y las cartas con las que s…
  - L180 `+ void Poll(double currentJd)` — Por frame: recoge posiciones nuevas, pide otras si el instante se ha detenido y actualiza la tabla.
  - L227 `+ void Redraw()`
  - L230 `~ void ComputeNowForVerification(double jd)` — Cálculo síncrono (capturas, CSV y verificación GC; fuera de los frames medidos).
  - L246 `~ void ShowConjunctionsOnlyForVerification()` — Activa «Solo conjunciones» (capturas por línea de comandos).
  - L248 `- Button Segment(string text, string tooltip, ButtonGroup group, StarSortOrder order)`
  - L259 `- void OnSearchChanged(string text)` — Filtro de texto (acción del usuario: asigna).
  - L286 `- void OnStarChosen(int index)` — Detalle de la estrella elegida (acción del usuario: asigna).
  - L307 `- void ShowError(string message)`

### `src/Presentation/Tables/ChartTable2D.cs`  ·  ns `PolarisDelta.Presentation.Tables`
- **`public partial class ChartTable2D : Control`** — Tablas técnicas de alta densidad dibujadas en _Draw con rejilla monoespaciada: cabecera (UT, día juliano, zod…
  - L42 `+ ChartFrame? Frame { get; set; }` — Carta cuyas posiciones y aspectos se listan (tránsitos en modo bi-rueda).
  - L45 `+ ChartFrame? Natal { get; set; }` — Carta natal de referencia en tránsitos (aporta las cúspides); null en carta simple.
  - L49 `+ OuterChartKind OuterKind { get; set; }` — Texto fijo de contexto (módulo y lugar).
  - L55 `+ double RealJulianDayUt { get; set; }` — Instante real (día juliano UT) que representa la carta cuando no es el suyo: en progresiones el frame lleva e…
  - L57 `+ string Title { get; set; }`
  - L60 `+ string HouseSystemName { get; set; }` — Texto fijo con el sistema de casas.
  - L66 `+ double LocalOffsetSeconds { get; set; }` — Si no es NaN, la cabecera muestra también la hora civil del lugar: UT más este desfase (segundos al este de G…
  - L69 `+ ChartSelection? Selection { get; set; }` — Cuerpo señalado y fijado, compartido con la rueda.
  - L81 `+ double DrawMicroseconds { get; }` — Tiempo de dibujo acumulado (µs), para la verificación por línea de comandos.
  - L83 `+ override void _Ready()`
  - L94 `+ override void _ExitTree()`
  - L96 `+ override void _GuiInput(InputEvent @event)`
  - L110 `- void OnMouseExited()`
  - L113 `- BodyRef? RowAt(Vector2 position)` — Cuerpo de la fila de Posiciones bajo el puntero (las filas son de la carta listada, nunca de la fija).
  - L122 `+ int DrawCount { get; private set; }` — Número de veces que se ha dibujado (para la verificación por línea de comandos).
  - L124 `+ override void _Draw()`
  - L133 `- void DrawTable()`
  - L166 `- float DrawHeader(ChartFrame frame, float x, float y)`
  - L226 `- float DrawPositions(ChartFrame frame, float x, float y)`
  - L320 `- float DrawProgressedAngle(float x, float y, string mark, string name, double longitude, bool hasHouses)` — Fila de un ángulo progresado: signo, posición, casa natal en que cae y longitud 0–360°.
  - L348 `- float DrawStars(ChartFrame chart, float x, float y)` — Las cuatro Estrellas Reales de Persia (con el punto cardinal que custodiaban: E, N, O, S) y, en un bloque apa…
  - L392 `- void DrawStarColumns(ChartFrame chart, in FixedStarPosition star, float x, float y)` — Signo y ° ' ", casa y conjunción de una fila de estrella (bloque de StarBlockWidth).
  - L415 `- void DrawColumnHeaders(float x, float y)`
  - L430 `- float DrawCusps(ChartFrame chart, float x, float y)`
  - L459 `- void DrawAspects(ChartFrame frame, float x, float y)`
  - L536 `- void DrawZodiacal(float x, float y, double longitude)`
  - L546 `- void DrawSectionTitle(float x, float y, string title)`
  - L552 `- void DrawLabel(float x, float y, string text, Color color, out float width)` — Texto fijo (cadena estática) en la posición de rejilla.
  - L559 `- void DrawChars(float x, float y, ReadOnlySpan<char> text, Color color)` — Texto variable carácter a carácter, a paso fijo (sin asignaciones).

### `src/Presentation/Tables/OuterChartKind.cs`  ·  ns `PolarisDelta.Presentation.Tables`
- **`public enum OuterChartKind`** — Qué es la carta que ChartTable2D lista sobre la natal en una bi-rueda (cambia los rótulos).
  - Transit, SolarReturn, Progression

### `src/Presentation/Text/AstroText.cs`  ·  ns `PolarisDelta.Presentation.Text`
- **`public static class AstroText`** — Nombres y glifos en español para la interfaz.
  - L27 `+ static string Sign(ZodiacSign sign)`
  - L29 `+ static string SignGlyph(ZodiacSign sign)`
  - L31 `+ static string House(int house)`
  - L33 `+ static string Body(CelestialBody body)`
  - L53 `+ static string BodyGlyph(CelestialBody body)`
  - L71 `+ static string AspectGlyph(AspectType type)`
  - L82 `+ static string DignityShort(EssentialDignity dignity)` — Abreviatura de 3 letras de la dignidad esencial ("" si no tiene).
  - L92 `+ static string SolarProximityShort(Core.Astro.SolarProximity proximity)` — Cazimi o combustión respecto al Sol (columna «Sol» de la tabla).
  - L99 `+ static string AyanamsaName(Ayanamsa ayanamsa)`
  - L123 `+ static string Aspect(AspectType type)`
  - L133 `+ static string Dignity(EssentialDignity dignity)`
  - L142 `+ static string SolarProximity(Core.Astro.SolarProximity p)`
  - L149 `+ static string HouseSystem(Core.Astro.HouseSystem system)`
  - L164 `+ static string Zodiac(ZodiacSettings zodiac)`
  - L171 `+ static string Coordinates(double latitude, double longitude, int decimals = 4)` — Coordenadas geográficas para la interfaz: 40.4165°N 3.7026°W con decimals decimales.
  - L179 `+ static string ZodiacalShort(double longitude)` — Longitud dentro del signo y signo: Leo 12°34'56" (redondeo al segundo, como las tablas).
  - L194 `+ static string RoyalStar(int index)` — Nombre en español de la Estrella Real index (orden de Core.Stars.RoyalStars).
  - L197 `+ static string RoyalGuardian(int index)` — Punto cardinal que custodiaba en la tradición persa (Este, Norte, Oeste, Sur).
  - L200 `+ static string RoyalPersianName(int index)` — Nombre persa tradicional (Tascheter, Venant, Satevis, Haftorang).
  - L203 `+ static string RoyalSeasonPoint(int index)` — Punto equinoccial o solsticial cercano hacia el 3000 a. C.
  - L219 `+ static string StarDesignation(string nomenclature)` — Designación de sefstars.txt legible: alTau → «α Tau», al-2Cap → «α² Cap», alCMa → «α CMa», 109Vir → «109 Vir»…

### `src/Presentation/Text/CharFormat.cs`  ·  ns `PolarisDelta.Presentation.Text`
- **`public static class CharFormat`** — Escritura de números y fechas en buffers char reutilizados, sin asignaciones (para el bucle por frame).
  - L13 `+ static int WriteInt(long value, int minDigits, Span<char> destination)` — Entero no negativo con al menos minDigits dígitos.
  - L32 `+ static int WriteFixed(double value, int decimals, int minIntegerDigits, bool forceSign, Span<char> destination)` — Valor en coma fija con decimals decimales, redondeado; con signo explícito si forceSign.
  - L52 `+ static int WriteDateTime(double julianDay, Span<char> destination)` — AAAA-MM-DD HH:MM:SS del día juliano (UT).
  - L69 `+ static int Write(ReadOnlySpan<char> text, Span<char> destination)`
  - L76 `+ static int PadTo(Span<char> destination, int from, int to)` — Rellena con espacios desde from hasta to.

### `src/Presentation/Text/DrawTimer.cs`  ·  ns `PolarisDelta.Presentation.Text`
- **`public struct DrawTimer`** — Cronómetro acumulado del tiempo de _Draw de un control (emisión de primitivas en el hilo principal), para la…
  - L15 `+ int Count { get; private set; }` — Número de dibujos medidos.
  - L18 `+ readonly double TotalMicroseconds { get; }` — Tiempo total acumulado, en microsegundos.
  - L20 `+ void Begin()`
  - L22 `+ void End()`

### `src/Presentation/Text/GlyphRun.cs`  ·  ns `PolarisDelta.Presentation.Text`
- **`public static class GlyphRun`** — Texto dibujado carácter a carácter con Font.DrawChar(Rid, Vector2, long, int, Color?, float), que recibe el c…
  - L33 `+ static void Draw(Font font, Rid canvasItem, float x, float baseline, ReadOnlySpan<char> text, float advance, int fontSize, Color color)` — Texto variable a paso fijo (fuente monoespaciada); los espacios no se dibujan.
  - L45 `+ static void Draw(Font font, Rid canvasItem, float x, float baseline, string text, float advance, int fontSize, Color color)` — Rótulo fijo a paso fijo.
  - L53 `+ static void DrawCentered(Font font, Rid canvasItem, string text, Vector2 at, int fontSize, float middle, Color color)` — Texto corto centrado en at (glifos de la rueda: símbolos de ancho propio y cifras).
  - L70 `- static void DrawOne(Font font, Rid canvasItem, Vector2 position, char c, int fontSize, Color color)`
  - L78 `- static float Advance(Font font, char c, int fontSize)`
  - L83 `- static byte StateOf(Font font, char c)` — Si la fuente (o una reserva explícita suya) tiene el glifo; se consulta una vez por carácter.
  - L101 `- static void Bind(Font font)`

### `src/Presentation/Text/TextCache.cs`  ·  ns `PolarisDelta.Presentation.Text`
- **`public static class TextCache`** — Cadenas precalculadas para dibujar texto variable en _Draw sin asignar: un string por carácter (ASCII, Latin-…
  - L14 `+ static readonly string[] Degrees` — "0°" … "29°".
  - L17 `+ static readonly string[] Minutes` — "00'" … "59'".
  - L20 `+ static string Char(char c)` — Cadena de un carácter; "?" si está fuera del rango cacheado.
  - L22 `- static string[] BuildChars()`
  - L30 `- static string[] BuildNumbers(int count, int digits, string suffix)`

### `src/Presentation/Theme/InstrumentTheme.cs`  ·  ns `PolarisDelta.Presentation.Theme`
- **`public static class InstrumentTheme`** — Estética de instrumento científico: paleta oscura neutra de alto contraste, controles planos (StyleBoxFlat) s…
  - L17 `+ static ThemeKind Kind { get; private set; }` — Tema activo.
  - L20 `+ static Color Background { get; }`
  - L21 `+ static Color Panel { get; }`
  - L22 `+ static Color Surface { get; }`
  - L23 `+ static Color SurfaceAlt { get; }`
  - L24 `+ static Color Border { get; }`
  - L25 `+ static Color Grid { get; }`
  - L26 `+ static Color Text { get; }`
  - L27 `+ static Color TextStrong { get; }`
  - L28 `+ static Color TextDim { get; }`
  - L29 `+ static Color TextFaint { get; }`
  - L30 `+ static Color Accent { get; }`
  - L31 `+ static Color AccentDim { get; }`
  - L32 `+ static Color Warm { get; }`
  - L33 `+ static Color Error { get; }`
  - L36 `+ static Color AspectHard { get; }` — Aspectos: tensos (90°, 180°), armónicos (60°, 120°) y conjunción.
  - L37 `+ static Color AspectSoft { get; }`
  - L38 `+ static Color AspectNeutral { get; }`
  - L41 `+ static Color AspectColor(AspectType type)` — Color de un aspecto según su familia (tenso, armónico o conjunción).
  - L52 `+ static Color AspectDistinct(AspectType type)` — Un color por aspecto (cinco tonos distinguibles): conjunción neutra, sextil verde, cuadratura roja, trígono a…
  - L69 `+ static Font Mono { get; }` — JetBrains Mono incluida en fonts/ (todas sus cifras tienen el mismo ancho), con los glifos astronómicos (♈ ☉…
  - L71 `+ static Godot.Theme Build(ThemeKind kind = ThemeKind.Dark)`
  - L174 `- static StyleBoxFlat Box(Color background, Color border)`
  - L195 `- static StyleBoxFlat WindowFrame(Color background)` — Marco de un diálogo: el fondo se extiende hacia arriba para cubrir la barra de título.
  - L206 `- static DpiTexture CheckIcon(Color color, bool isChecked)` — Casilla de 16 px (SVG: nítida en HiDPI), vacía o con la marca.
  - L209 `- static DpiTexture CloseIcon(Color color)`
  - L211 `- static DpiTexture Icon(Color color, string shapes)`
  - L215 `- static StyleBoxLine Line(Color color, bool vertical)`
  - L217 `- static Font CreateMono()`

### `src/Presentation/Theme/ThemeKind.cs`  ·  ns `PolarisDelta.Presentation.Theme`
- **`public enum ThemeKind`** — Temas de la interfaz.
  - Dark, Light, Night

### `src/Presentation/Theme/ThemePalette.cs`  ·  ns `PolarisDelta.Presentation.Theme`
- **`public sealed class ThemePalette`** — Colores de un tema.
  - L8 `+ required Color Background { get; init; }`
  - L9 `+ required Color Panel { get; init; }`
  - L10 `+ required Color Surface { get; init; }`
  - L11 `+ required Color SurfaceAlt { get; init; }`
  - L12 `+ required Color Border { get; init; }`
  - L13 `+ required Color Grid { get; init; }`
  - L14 `+ required Color Text { get; init; }`
  - L17 `+ required Color TextStrong { get; init; }` — Texto de botones pulsados y elementos resaltados.
  - L18 `+ required Color TextDim { get; init; }`
  - L19 `+ required Color TextFaint { get; init; }`
  - L20 `+ required Color Accent { get; init; }`
  - L21 `+ required Color AccentDim { get; init; }`
  - L22 `+ required Color Warm { get; init; }`
  - L23 `+ required Color Error { get; init; }`
  - L24 `+ required Color AspectHard { get; init; }`
  - L25 `+ required Color AspectSoft { get; init; }`
  - L26 `+ required Color AspectNeutral { get; init; }`
  - L29 `+ required Color AspectSextile { get; init; }` — Sextil y oposición con tono propio (mapa de ciclos), distinto del trígono y la cuadratura.
  - L30 `+ required Color AspectOpposition { get; init; }`
  - L32 `+ static readonly ThemePalette Dark`
  - L55 `+ static readonly ThemePalette Light`
  - L79 `+ static readonly ThemePalette Night` — Tema nocturno: fondo casi negro y superficies gris azulado, con contraste cómodo y acentos discretos.
  - L102 `+ static ThemePalette For(ThemeKind kind)`

### `src/Presentation/Wheel/WheelBackdrop2D.cs`  ·  ns `PolarisDelta.Presentation.Wheel`
- **`public partial class WheelBackdrop2D : Control`** — Capa de fondo de ZodiacWheel2D: disco, anillo de signos graduado, círculos, casas y ejes.
  - L41 `+ int DrawCount { get; private set; }` — Número de veces que se ha dibujado (para la verificación por línea de comandos).
  - L43 `+ DrawTimer Timer`
  - L45 `+ override void _Ready()`
  - L59 `+ void Sync(ChartFrame? inner, bool biWheel)` — Actualiza lo que el fondo representa y pide redibujarlo solo si cambió.
  - L78 `- static bool SameHouses(in HouseCusps a, in HouseCusps b)`
  - L89 `+ override void _Draw()`
  - L98 `- void DrawBackdrop()`
  - L124 `- void DrawSignRing(double r0, double r1)`
  - L148 `- void DrawDegreeTicks(double r1)`
  - L160 `- void DrawHouses(double r1, double planetsInner, double aspectRadius, double cuspOuter)`
  - L197 `- void DrawAxis(double longitude, double outerRadius, double innerRadius, Color color, float width)`
  - L203 `- void DrawCircleLine(double radius, Color color, float width)`
  - L206 `- void DrawCentered(string text, Vector2 at, int fontSize, Color color)`

### `src/Presentation/Wheel/WheelGeometry.cs`  ·  ns `PolarisDelta.Presentation.Wheel`
- **`public readonly struct WheelGeometry`** — Geometría de la rueda para un tamaño de control y una longitud de referencia (la que queda a la izquierda: el…
  - L15 `+ const double Margin = 28.0` — Margen exterior para las etiquetas de los ángulos (AC, MC…).
  - L18 `+ const double MinRadius = 60.0` — Radio mínimo con el que se dibuja la rueda.
  - L20 `+ WheelGeometry(Vector2 size, double reference)`
  - L27 `+ Vector2 Center { get; }`
  - L29 `+ double Radius { get; }`
  - L31 `+ double Reference { get; }`
  - L33 `+ bool IsDrawable { get; }`
  - L35 `+ int FontSize(double fraction)`
  - L38 `+ double ScreenAngle(double longitude)` — Ángulo de pantalla de Godot (radianes, horario desde +X) para una longitud eclíptica.
  - L40 `+ Vector2 Point(double longitude, double radius)`
  - L50 `+ static int CircleSegments(double radius)` — Segmentos de un círculo de radius px con flecha < 0,1 px (a 400 px, 160 en lugar de un valor fijo de 256: el…

### `src/Presentation/Wheel/WheelRings.cs`  ·  ns `PolarisDelta.Presentation.Wheel`
- **`public readonly struct WheelRings`** — Radios de los anillos de la rueda (px) para un radio exterior y un tipo de carta.
  - L6 `+ WheelRings(double radius, bool biWheel, bool houses)`
  - L16 `+ double Outer { get; }` — Borde exterior del anillo de signos.
  - L19 `+ double Signs { get; }` — Borde interior del anillo de signos (exterior de los cuerpos).
  - L22 `+ double Split { get; }` — Separación entre tránsitos y carta fija en bi-rueda; −1 en rueda simple.
  - L25 `+ double PlanetsInner { get; }` — Borde interior del anillo de cuerpos.
  - L28 `+ double Aspects { get; }` — Radio del disco de aspectos.

### `src/Presentation/Wheel/ZodiacWheel2D.cs`  ·  ns `PolarisDelta.Presentation.Wheel`
- **`public partial class ZodiacWheel2D : Control`** — Rueda zodiacal vectorial dibujada en _Draw: anillo de signos graduado, casas y ejes, planetas con anti-solapa…
  - L53 `+ ChartFrame? Inner { get; set; }` — Carta principal (o natal en bi-rueda).
  - L56 `+ ChartFrame? Outer { get; set; }` — Tránsitos para la bi-rueda; null = rueda simple.
  - L58 `+ bool ShowAspects { get; set; }`
  - L61 `+ ChartSelection? Selection { get; set; }` — Cuerpo señalado y fijado, compartido con la tabla.
  - L76 `+ event Action<double>? TimeStepRequested` — Rueda del ratón sobre la carta: paso de tiempo pedido en días (arriba = adelante; 1 h, con Mayús 1 día y con…
  - L78 `+ override void _Ready()`
  - L89 `+ override void _ExitTree()`
  - L92 `+ int DrawCount { get; private set; }` — Número de veces que se ha dibujado la capa de cuerpos y aspectos (verificación por línea de comandos).
  - L95 `+ int BackdropDrawCount { get; }` — Número de veces que se ha dibujado el fondo.
  - L98 `+ double DrawMicroseconds { get; }` — Tiempo de dibujo acumulado de las dos capas (µs) y dibujos de la capa de cuerpos.
  - L105 `+ void Refresh()` — Pide redibujar la carta: siempre cuerpos y aspectos; el fondo solo si cambió su geometría.
  - L112 `+ void RefreshAll()` — Redibuja las dos capas (cambio de tema).
  - L121 `+ override void _GuiInput(InputEvent @event)`
  - L149 `- static double WheelStep(InputEventMouseButton button)`
  - L152 `- void OnMouseExited()`
  - L154 `- BodyRef? BodyAt(Vector2 position)`
  - L160 `+ override string _GetTooltip(Vector2 atPosition)` — Nombre y posición eclíptica del cuerpo situado bajo el cursor.
  - L191 `- bool TryHit(Vector2 cursor, out ChartFrame? chart, out bool fixedRing, out int index, out int n, out double fortune, out bool isDay)` — Glifo bajo el cursor: carta a la que pertenece, si es la fija de una bi-rueda y su índice (n = la Parte de la…
  - L224 `- bool HitRing(ChartFrame chart, double outerEdge, double innerEdge, Vector2 cursor, out int index, out int n, out double fortune, out bool isDay)`
  - L254 `+ override void _Draw()`
  - L269 `- void DrawChart(ChartFrame inner, ChartFrame? outer)`
  - L286 `- void DrawBodies(ChartFrame chart, double outerEdge, double innerEdge, Color color, bool fixedRing)`
  - L358 `- int FillAngles(ChartFrame chart, out int count, out double fortune, out bool isDay)` — Longitudes a repartir: los cuerpos (índices 0..n−1) y, si la carta tiene casas propias, la Fortuna en el índi…
  - L381 `- static int AngleIndex(ChartFrame chart, int n)` — Índice del ascendente progresado en el reparto de FillAngles (el medio cielo va después).
  - L383 `- void DrawAspects(ChartFrame inner, ChartFrame? outer, double radius)`
  - L425 `- void DrawCentered(string text, Vector2 at, int fontSize, float middle, Color color)`

## tests/ (52 ficheros)

### `tests/PolarisDelta.Core.Tests/AngleAndFormatTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class AngleAndFormatTests`**
  - L14 Normalize360_wraps
  - L22 Separation_is_minimal_arc
  - L26 Dms_rounds_to_nearest_arcsecond_with_carry_into_next_sign
  - L35 Dms_formats_degrees_minutes_seconds
  - L43 Dms_wraps_360_to_aries
  - L54 FormatSigned_writes_sign_and_dms

### `tests/PolarisDelta.Core.Tests/AngularSpreadTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class AngularSpreadTests`**
  - L11 Separated_angles_are_unchanged
  - L20 Cluster_is_spread_symmetrically_and_keeps_order
  - L31 Cluster_across_zero_degrees_is_spread
  - L43 Dense_random_sets_end_without_overlaps
  - L60 Spread_does_not_allocate

### `tests/PolarisDelta.Core.Tests/Arcsec.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal static class Arcsec`**

### `tests/PolarisDelta.Core.Tests/AspectTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class AspectTests`**
  - L12 Orb_is_distance_to_exact_angle_not_separation
  - L23 Aspect_carries_max_orb_of_its_definition
  - L34 Conjunction_across_zero_aries
  - L45 Faster_body_past_exact_is_separating
  - L55 Opposition_approaching_180_is_applying
  - L70 Retrograde_body_moving_away_is_separating
  - L83 Out_of_orb_returns_false
  - L90 FindWithin_reports_every_pair_once

### `tests/PolarisDelta.Core.Tests/AstroMapReference.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal readonly record struct AstroMapReference(double Jd, CelestialBody Body, double Latitude, double Midheaven, double Ascendant, double Descendant)`** — Línea de referencia: instante, cuerpo, latitud y longitudes geográficas de sus líneas MC, ASC y DSC calculada…
- **`internal readonly record struct AstroMapAzimuth(double Jd, CelestialBody Body, double Latitude, double Longitude, double Azimuth, double Altitude)`** — Acimut (desde el norte hacia el este) y altura verdadera de swe_azalt para un cuerpo y un lugar.
- **`internal readonly record struct AstroMapPathPoint(double MaximumJd, double Jd, double Latitude, double Longitude)`** — Punto de la línea central de swe_sol_eclipse_where en el instante Jd del eclipse con máximo MaximumJd.

### `tests/PolarisDelta.Core.Tests/AstroMapReferenceData.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal static class AstroMapReferenceData`**

### `tests/PolarisDelta.Core.Tests/AstroMapTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class AstroMapTests`** — Astrocartografía frente a Swiss Ephemeris C 2.10.03 (AstroMapReferenceData, generado con tests/tools/generate…
  - L34 Lines_from_exact_samples_match_swiss_ephemeris_c
  - L50 Lines_from_the_interpolated_timeline_match_swiss_ephemeris_c
  - L83 Horizon_curve_points_lie_on_the_horizon_and_close_at_the_circumpolar_limit
  - L126 Compute_rejects_topocentric_frames_and_does_not_allocate

### `tests/PolarisDelta.Core.Tests/BoundaryTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class BoundaryTests`** — Límites exactos, argumentos no válidos y tablas completas: lo que las pruebas de mutación (docs/VERIFICACION.…
  - L33 Coordinates_out_of_range_are_rejected
  - L52 Civil_time_ambiguity_and_offsets
  - L68 Houses_index_and_opposite_angles
  - L79 Dignities_of_every_body_in_every_sign
  - L101 Zodiac_equality_ignores_the_ayanamsa_only_when_tropical
  - L117 Sign_of_a_longitude
  - L120 Aspect_orb_limit_is_included_and_a_full_buffer_stops
  - L141 Solar_proximity_limits
  - L158 Signed_angles_text
  - L171 Impossible_julian_calendar_dates_are_rejected
  - L175 Julian_calendar_limits_are_accepted
  - L183 Glyph_spreading_edge_sizes
  - L207 Horizon_curve_on_the_equator_is_two_meridians
  - L225 Map_lines_of_each_body_are_its_own
  - L259 Chart_requests_without_a_place_or_without_utc_are_rejected
  - L273 J2000_projection_holds_at_both_ends_of_the_range
  - L300 Nearest_body_to_a_star
  - L315 Star_catalog_is_ordered_by_name_and_brightness
  - L327 Star_records_with_repeated_designation_are_merged
  - L342 Eclipse_queries_out_of_range_are_rejected
  - L366 Csv_rejects_bad_rows_and_writes_missing_values_empty
  - L379 Settings_numbers_out_of_int_range_use_the_fallback
  - L397 Transits_use_the_zodiac_of_the_natal_chart
  - L410 Chart_aspects_are_complete
  - L426 Unknown_star_is_reported_as_unavailable
  - L435 A_disposed_service_rejects_every_query
  - L454 Answers_do_not_depend_on_the_epoch_or_zodiac_asked_before
  - L484 Positions_cross_the_1800_file_change_in_any_order
  - L506 Missing_ephemeris_files_are_an_error_at_startup

### `tests/PolarisDelta.Core.Tests/BundledFilesTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class BundledFilesTests`** — Los ficheros binarios del repositorio (efemérides, catálogos y fuentes) no se pueden revisar leyendo un PR: a…
  - L16 Binary_files_match_their_recorded_sha256

### `tests/PolarisDelta.Core.Tests/ChartMathTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class ChartMathTests`**
  - L15 IsDayChart_uses_sun_above_horizon
  - L19 Prototype_day_night_bug_case
  - L28 Night_fortune_reverses_luminaries
  - L34 Dignities_classification
  - L44 Cazimi_and_combust

### `tests/PolarisDelta.Core.Tests/CivilTimeTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class CivilTimeTests`**
  - L11 Madrid_winter_is_utc_plus_one
  - L19 Madrid_summer_is_utc_plus_two
  - L26 Historical_rules_are_used_not_current_ones
  - L36 Nonexistent_spring_forward_time_is_rejected
  - L43 Ambiguous_fall_back_time_requires_a_policy
  - L54 Local_mean_time_uses_the_longitude_of_the_place
  - L78 Julian_calendar_dates_convert_to_the_proleptic_gregorian_calendar
  - L85 Julian_calendar_day_numbers_match_swe_julday

### `tests/PolarisDelta.Core.Tests/CsvTableTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class CsvTableTests`**
  - L14 Writes_rfc4180_with_invariant_round_trip_numbers_under_any_culture
  - L42 Rejects_rows_of_the_wrong_width_and_saves_utf8_with_bom

### `tests/PolarisDelta.Core.Tests/CycleReferenceData.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal static class CycleReferenceData`**

### `tests/PolarisDelta.Core.Tests/CycleReferenceTypes.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal sealed record CycleReferenceEvent(double JulianDayUt, int Angle)`**
- **`internal sealed record CycleReferenceCase(string Name, CelestialBody Transit, CelestialBody Target, bool Natal, int[] Angles, double StartJd, double EndJd, bool Lahiri, CycleReferenceEvent[] Events)`**
- **`internal sealed record FixedReferenceEvent(double JulianDayUt, int Key, int Angle)`** — Evento frente a una referencia fija: Key es el signo (0 = Aries) o el ángulo (0 = ASC, 1 = MC).
- **`internal sealed record FixedReferenceCase(string Name, CelestialBody Transit, string Kind, int[] Angles, double StartJd, double EndJd, bool Lahiri, FixedReferenceEvent[] Events)`** — Caso con referencias fijas: Kind es "Cardinal", "AllSigns" o "Angles" (ASC y MC natales).
- **`internal sealed record StationReferenceEvent(double JulianDayUt, CelestialBody Target, int Angle, double Offset)`** — Estación sin cruce: instante, referencia, ángulo y fase − ángulo (grados) en la estación.
- **`internal sealed record StationReferenceCase(string Name, CelestialBody Transit, CelestialBody[] Targets, bool Natal, int[] Angles, double Orb, double StartJd, double EndJd, bool Lahiri, StationReferenceEvent[] Events)`** — Caso de estaciones: un tránsito sobre varios puntos natales o sobre otro tránsito.

### `tests/PolarisDelta.Core.Tests/CycleSearchTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class CycleSearchTests`** — Búsqueda de ciclos frente a Swiss Ephemeris C 2.10.03 (CycleReferenceData, generado con tests/tools/generate_…
  - L33 A_search_across_1800_matches_both_ephemeris_blocks
  - L73 Finds_the_same_instants_as_swiss_ephemeris_c
  - L93 Refined_events_satisfy_the_aspect_with_the_wrapper_itself
  - L129 Groups_retrograde_repetitions_into_series
  - L149 Sidereal_changes_returns_to_natal_points_but_not_transit_pairs
  - L174 Validation_rejects_incomplete_queries
  - L182 Out_of_range_dates_report_the_ephemeris_error
  - L193 Job_runs_in_background_and_publishes_the_result

### `tests/PolarisDelta.Core.Tests/DifferentialReferenceTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class DifferentialReferenceTests`** — Muestra fija de las pruebas diferenciales de tools/DiffFuzz: entradas aleatorias y respuestas de Swiss Epheme…
  - L36 Positions_match
  - L59 Houses_match
  - L80 Ayanamsas_match
  - L87 Sidereal_time_matches
  - L94 Fixed_stars_match
  - L108 Utc_to_julian_day_matches
  - L120 Calendars_match
  - L137 Civil_times_match

### `tests/PolarisDelta.Core.Tests/EarlyCycleReferenceData.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal static class EarlyCycleReferenceData`**

### `tests/PolarisDelta.Core.Tests/EarlyReferenceData.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal static class EarlyReferenceData`**

### `tests/PolarisDelta.Core.Tests/EclipseReference.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal sealed record EclipseReference(EclipseKind Kind, EclipseType Type, bool Central, double MaximumJd, double BeginJd, double EndJd, double TotalBeginJd, double TotalEndJd, double Magnitude, double PenumbralMagnitude, double MaximumLatitude, double MaximumLongitude, int SarosSeries, int SarosMember)`** — Eclipse de referencia (ver EclipseReferenceData); contactos ausentes = NaN.

### `tests/PolarisDelta.Core.Tests/EclipseReferenceData.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal static class EclipseReferenceData`**

### `tests/PolarisDelta.Core.Tests/EclipseSearchTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class EclipseSearchTests`** — Eclipses 2000–2050 frente a Swiss Ephemeris C 2.10.03 (EclipseReferenceData, generado con tests/tools/generat…
  - L27 Finds_the_same_eclipses_as_swiss_ephemeris_c
  - L82 Agrees_with_published_nasa_values
  - L96 Eclipses_happen_near_the_nodes_and_longitudes_follow_the_zodiac
  - L118 Rejects_invalid_requests_and_reports_out_of_range
  - L161 A_search_across_the_1800_file_switch_finds_the_eclipses_of_both_files

### `tests/PolarisDelta.Core.Tests/EphemerisFixture.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class EphemerisFixture : IDisposable`** — Una sola instancia de EphemerisService para todos los tests (como en la aplicación).
- **`public sealed class EphemerisCollection : ICollectionFixture<EphemerisFixture>`**

### `tests/PolarisDelta.Core.Tests/EphemerisServiceTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class EphemerisServiceTests`**
  - L19 Utc_to_julian_day_ut1_is_within_a_second_of_utc
  - L26 Utc_to_julian_day_rejects_non_utc
  - L32 Date_outside_se1_range_is_an_error_not_a_silent_moshier_fallback
  - L43 Nodes_have_real_speed
  - L54 Sidereal_equals_tropical_minus_ayanamsa
  - L67 Switching_zodiac_does_not_leak_global_state
  - L78 Polar_placidus_fails_loudly
  - L95 Disposed_service_throws
  - L104 Switching_between_the_1200_and_1800_files_gives_the_same_positions_as_a_fresh_service

### `tests/PolarisDelta.Core.Tests/ErisReferenceData.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal static class ErisReferenceData`**

### `tests/PolarisDelta.Core.Tests/ErisTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class ErisTests`** — Eris, asteroide (136199): único cuerpo con fichero propio, ephe/ast136/s136199.se1.
  - L26 Positions_match_swiss_ephemeris_c_within_one_arcsecond
  - L57 Positions_match_the_ephemeris_published_by_astrodienst
  - L66 Missing_file_is_reported_and_skipped_instead_of_zero_aries

### `tests/PolarisDelta.Core.Tests/FixedStarCatalogTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class FixedStarCatalogTests`** — Catálogo completo de sefstars.txt, sus posiciones (FixedStarSky) frente a Swiss Ephemeris C y las cuatro Estr…
  - L31 Catalog_has_one_entry_per_designation_with_names_and_magnitudes
  - L69 Catalog_rejects_malformed_records
  - L77 Whole_catalog_matches_swiss_ephemeris_c_within_one_arcsecond
  - L111 Natal_chart_has_the_four_royal_stars_apart_from_the_fixed_stars
  - L141 Worker_delivers_the_requested_sky_without_allocating_on_the_caller_thread

### `tests/PolarisDelta.Core.Tests/FixedStarIndex.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal static class FixedStarIndex`** — Designación de cada estrella (alVir) → número de registro, como recorre el catálogo la vista Estrellas.

### `tests/PolarisDelta.Core.Tests/FixedTargetCycleTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class FixedTargetCycleTests`** — Ciclos con referencias fijas frente a Swiss Ephemeris C 2.10.03: ingresiones del Sol (comparadas con swe_solc…
  - L38 Finds_the_same_instants_as_swiss_ephemeris_c
  - L72 Retrograde_sign_ingresses_form_series
  - L84 Ingresses_ignore_the_aspect_selection_and_need_no_aspects
  - L108 Natal_angles_require_birth_place
  - L126 Target_keys_are_distinct_per_kind

### `tests/PolarisDelta.Core.Tests/FortuneAndStarsTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class FortuneAndStarsTests`** — Parte de la Fortuna y estrellas fijas en ChartFrame (tabla y rueda de la escena principal): mismos valores qu…
  - L28 Copied_chart_keeps_fortune_sect_and_fixed_stars
  - L51 Moving_sky_fortune_matches_direct_chart_and_does_not_allocate

### `tests/PolarisDelta.Core.Tests/FoundationLibraryTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class FoundationLibraryTests : IClassFixture<PlaceCatalogFixture>`** — Biblioteca de cartas fundacionales del repositorio (data/mundane/foundations.tsv).
  - L39 Every_foundation_matches_its_place_in_the_catalog
  - L58 Julian_document_date_is_converted_and_noon_is_local_mean_time
  - L74 Malformed_lines_report_their_number
  - L90 Charts_match_swiss_ephemeris_reference
  - L127 Cycles_over_foundation_charts_match_swiss_ephemeris_reference

### `tests/PolarisDelta.Core.Tests/FoundationReferenceData.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal static class FoundationReferenceData`**

### `tests/PolarisDelta.Core.Tests/FuzzingRegressionTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class FuzzingRegressionTests`** — Un test por cada fallo que encontraron las pruebas diferenciales (docs/VERIFICACION.md).
  - L32 Star_based_ayanamsas_survive_loading_a_fixed_star
  - L52 Ayanamsa_constants_are_those_of_the_current_library
  - L58 Placidus_converges_next_to_the_polar_circle
  - L70 Timeline_projects_on_the_j2000_ecliptic
  - L94 Whole_sign_cusps_are_sign_boundaries_in_every_zodiac
  - L111 Impossible_instants_are_declared_errors
  - L129 Historical_offsets_keep_their_seconds
  - L138 Progressed_day_does_not_go_through_the_calendar
  - L165 Alcabitius_has_cusps_at_the_poles
  - L182 Alcabitius_degenerate_semi_arc_is_that_of_the_C_library
  - L204 Timeline_follows_light_deflection_behind_the_Sun
  - L227 Unknown_zone_is_an_error

### `tests/PolarisDelta.Core.Tests/HouseOfTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class HouseOfTests`**
  - L18 HouseOf_assigns_by_cusp_arcs_including_wrap_through_aries

### `tests/PolarisDelta.Core.Tests/LocalSpaceAndEclipsePathTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class LocalSpaceAndEclipsePathTests`** — Espacio Local y trayectoria de eclipses frente a Swiss Ephemeris C 2.10.03 (AstroMapReferenceData): acimut y…
  - L33 Azimuths_match_swe_azalt
  - L73 Central_line_matches_swe_sol_eclipse_where
  - L103 Partial_eclipses_have_no_central_line

### `tests/PolarisDelta.Core.Tests/ModuleTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class ModuleTests`**
  - L20 World_snapshot_includes_mercury_and_eris
  - L34 Natal_chart_converts_local_time_and_computes_night_fortune
  - L54 Country_and_city_differ_because_location_is_really_used
  - L69 Transits_use_natal_houses_and_cross_aspects
  - L82 Sidereal_chart_shifts_by_ayanamsa

### `tests/PolarisDelta.Core.Tests/MundaneCycleTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class MundaneCycleTests`** — Ciclos de Mundial: preselecciones y grandes conjunciones frente a Swiss Ephemeris C 2.10.03.
  - L22 Every_preset_builds_a_valid_query_of_all_pairs_without_natal_points
  - L41 Great_conjunction_preset_matches_two_centuries_of_swiss_ephemeris_c

### `tests/PolarisDelta.Core.Tests/NatalChartStoreTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class NatalChartStoreTests : IDisposable`**
  - L28 Creates_folder_and_round_trips_all_fields
  - L54 Update_delete_and_order_by_name
  - L76 Ambiguous_time_needs_a_choice_that_is_stored
  - L101 Schema_1_database_is_migrated_keeping_its_charts
  - L131 Birth_data_converts_with_historical_rules
  - L144 Validation_rejects_bad_input
  - L156 Rejects_newer_schema
  - L171 User_folder_is_profile_plus_polarisdelta

### `tests/PolarisDelta.Core.Tests/PlaceCatalogTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class PlaceCatalogFixture`** — Catálogo real del repositorio (data/geo), cargado una vez.
- **`public sealed class PlaceCatalogTests(PlaceCatalogFixture fixture) : IClassFixture<PlaceCatalogFixture>`**
  - L38 Loads_full_dataset
  - L46 Small_towns_and_national_capitals_are_included
  - L59 Map_click_picks_the_most_populous_place_nearby
  - L73 Map_click_matches_an_exhaustive_distance_scan
  - L97 Search_ignores_accents_and_case
  - L108 Prefix_matches_rank_by_population
  - L118 Country_filter_after_comma_by_spanish_name_or_code
  - L126 Spanish_exonyms_find_big_cities
  - L135 Ligatures_and_special_letters_are_folded
  - L143 Every_place_has_a_resolvable_iana_zone
  - L152 Countries_have_spanish_names_and_capitals
  - L164 Country_search_by_prefix_contains_and_code
  - L177 Search_returns_all_matches_beyond_the_old_eighty_result_limit
  - L189 Search_returns_nothing_for_unknown_or_empty_text
  - L197 Describe_and_geoname_lookup_round_trip
  - L207 Search_groups_by_relevance_then_population_and_honours_the_limit
- **`public sealed class FullPlaceCatalogFixture`** — Catálogo completo (principal y fragmentos cities-extra-N.tsv.gz), cargado una vez.
- **`public sealed class FullPlaceCatalogTests(PlaceCatalogFixture main, FullPlaceCatalogFixture full) : IClassFixture<PlaceCatalogFixture>, IClassFixture<FullPlaceCatalogFixture>`**
  - L287 Loads_every_populated_place_in_shards
  - L296 Main_file_rows_keep_their_index
  - L310 Places_without_registered_population_are_searchable

### `tests/PolarisDelta.Core.Tests/ProgressionReferenceData.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal static class ProgressionReferenceData`**

### `tests/PolarisDelta.Core.Tests/ReferenceData.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal static class ReferenceData`**

### `tests/PolarisDelta.Core.Tests/ReferenceTypes.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal sealed record RefPosition(CelestialBody Body, ZodiacSettings Zodiac, bool Topocentric, double Longitude, double Latitude, double Speed, double Declination)`**
- **`internal sealed record RefHouses(HouseSystem System, ZodiacSettings Zodiac, double[] Cusps, double Ascendant, double Midheaven, double Armc, double Vertex)`**
- **`internal sealed record RefStar(string Name, double Longitude, double Latitude, double Declination)`**
- **`internal sealed record ReferenceCase(string Name, int Year, int Month, int Day, double HourUt, GeoLocation Location, RefPosition[] Positions, RefHouses[] Houses, RefStar[] Stars)`**

### `tests/PolarisDelta.Core.Tests/ReturnReferenceData.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal static class ReturnReferenceData`**

### `tests/PolarisDelta.Core.Tests/SecondaryProgressionTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class SecondaryProgressionTests`** — Progresiones secundarias frente a Swiss Ephemeris C 2.10.03 (ProgressionReferenceData: posiciones del día pro…
  - L34 Progressed_charts_match_swiss_ephemeris_c
  - L75 Frame_angles_match_the_exact_calculation_without_allocating
  - L123 Frame_angles_follow_swiss_ephemeris_inside_the_polar_circles
  - L160 Interpolated_obliquity_follows_swiss_ephemeris
  - L182 At_birth_the_progressed_chart_is_the_natal_chart
  - L201 Midheaven_advances_by_the_solar_arc_and_the_sun_by_a_degree_a_year
  - L214 Houses_from_armc_validate_their_input_and_report_polar_failures
  - L228 Invalid_natal_charts_are_rejected

### `tests/PolarisDelta.Core.Tests/SolarReturnTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class SolarReturnTests`** — Revolución solar frente a Swiss Ephemeris C 2.10.03 (ReturnReferenceData: instante de swe_solcross_ut y carta…
  - L35 Solar_returns_match_swiss_ephemeris_c
  - L85 Lunar_returns_match_swiss_ephemeris_c
  - L107 Lunar_return_charts_match_swiss_ephemeris_c
  - L136 Lunar_returns_are_consecutive_and_number_zero_is_the_birth
  - L155 Lunar_return_can_be_relocated_and_rejects_invalid_requests
  - L174 Natal_sun_of_the_application_matches_the_reference
  - L188 Return_number_zero_is_the_birth_itself
  - L198 Sun_of_the_return_chart_is_the_natal_sun
  - L215 Sidereal_return_comes_later_by_the_precession
  - L226 House_system_can_differ_from_the_natal_one
  - L238 Invalid_requests_are_rejected
  - L267 Search_finds_the_nearest_crossing_from_either_side
  - L284 Return_just_after_the_1800_file_switch_does_not_depend_on_where_the_search_starts
  - L303 Julian_day_to_utc_is_the_inverse_of_utc_to_julian_day
  - L324 Frame_over_natal_takes_natal_houses_and_cross_aspects_without_allocating

### `tests/PolarisDelta.Core.Tests/StarReferenceData.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`internal sealed record StarReference(string Instant, double JulianDayUt, bool Lahiri, string Nomenclature, double Longitude, double Latitude, double Declination)`** — Posición de referencia: instante (JD UT), Lahiri o tropical, designación, longitud, latitud y declinación.
- **`internal static class StarReferenceData`**

### `tests/PolarisDelta.Core.Tests/StationCycleTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class StationCycleTests`** — Estaciones que tocan el aspecto sin cruzarlo frente a Swiss Ephemeris C 2.10.03 (barrido independiente de la…
  - L34 Finds_the_same_stations_as_swiss_ephemeris_c
  - L65 Stations_are_off_by_default_and_do_not_change_crossings
  - L86 Validation_rejects_bad_orbs

### `tests/PolarisDelta.Core.Tests/StorageSecurityTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class StorageSecurityTests : IDisposable`** — Ficheros del usuario dañados o manipulados y permisos con los que se guardan (SECURITY.md).
  - L27 Settings_written_by_godot_config_file_are_read_and_round_trip
  - L43 Settings_ignore_objects_and_anything_that_is_not_text_or_integer
  - L58 Oversized_settings_are_ignored
  - L74 Tampered_database_is_reported_as_store_error
  - L93 User_files_are_private_to_their_owner

### `tests/PolarisDelta.Core.Tests/SwissEphemerisReferenceTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class SwissEphemerisReferenceTests`** — Compara el wrapper (SwissEphNet) con swetest (Swiss Ephemeris en C) sobre los mismos ficheros .se1; los casos…
  - L32 Positions_match_swetest_within_one_arcsecond
  - L50 Houses_match_swetest_within_one_arcsecond
  - L69 Fixed_stars_match_swetest_within_one_arcsecond

### `tests/PolarisDelta.Core.Tests/TimelineAccuracyTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class TimelineAccuracyTests`** — La interpolación del precálculo frente al cálculo directo con Swiss Ephemeris, en instantes pseudoaleatorios…
  - L62 Interpolated_positions_match_swiss_ephemeris
  - L143 Interpolated_houses_match_swiss_ephemeris

### `tests/PolarisDelta.Core.Tests/TimelineBehaviorTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class TimelineBehaviorTests`** — Comportamiento del precálculo: ventanas, doble búfer, casas/aspectos del frame y Zero-GC.
  - L24 Evaluate_outside_window_returns_false
  - L37 Frame_matches_chart_calculator_houses_and_aspects
  - L81 Transit_frame_uses_natal_houses_and_cross_aspects
  - L113 Evaluate_does_not_allocate
  - L144 Streaming_quick_build_shows_the_instant_and_adopts_the_full_window_from_the_background
  - L186 Streaming_dispose_does_not_wait_for_a_running_prefetch
  - L205 Streaming_prefetches_in_background_without_allocating_on_caller_thread
  - L257 Julian_calendar_round_trips_and_matches_swe_julday
  - L285 Streaming_backs_off_after_persistent_prefetch_failures

### `tests/PolarisDelta.Core.Tests/WorldOutlineTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class WorldOutlineTests`** — Contorno del mundo del repositorio (data/geo/world.tsv.gz) y formato del fichero.
  - L12 Loads_the_repository_outline
  - L37 Parses_lines_and_rejects_malformed_input

### `tests/PolarisDelta.Core.Tests/ZeroAllocationTests.cs`  ·  ns `PolarisDelta.Core.Tests`
- **`public sealed class ZeroAllocationTests`** — Política Zero-GC: las rutas pensadas para bucles por frame no deben asignar memoria.
  - L20 Aspects_and_formatting_do_not_allocate
  - L40 SwissEphNet_calc_allocations_are_bounded

