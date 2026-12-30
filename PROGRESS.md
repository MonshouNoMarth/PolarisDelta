# PROGRESS.md — PolarisDelta

Registro de avance. Mantener detallados solo los últimos 5–10 PRs; compactar lo anterior en
"Historial resumido".

## Estado actual (2026-12-30)

Primer bloque visual operativo: escena principal `scenes/Main.tscn` con rueda zodiacal vectorial, tablas
técnicas, navegación Mundial / País / Ciudad / Natal / Tránsitos / Revolución solar / Progresiones, conmutador Tropical/Sideral y control temporal
(reproducción, pasos y *scrubbing*). Tránsitos tiene una vista **Ciclos** (PR #9): instantes exactos de aspecto
entre los cuerpos en tránsito y los puntos natales elegidos (o entre tránsitos) en un rango de fechas. Mundial tiene
la misma vista (PR #10) para conjunciones mayores y ciclos planetarios, con preselecciones. Desde PR #11 Ciclos
admite referencias fijas: ingresiones (cardinales o de los 12 signos) en Mundial y ASC/MC natales en Tránsitos, y
desde PR #12 marca las estaciones que tocan un aspecto sin cruzarlo (orbe de 1° a 3°). Mundial tiene además una
vista **Eclipses** (PR #13): eclipses solares y lunares de un rango con tipo, magnitud, Saros, posiciones y contactos. Ciudad tiene una vista **Mapa** (PR #14): mapa del mundo
equirectangular con costas y fronteras de Natural Earth; un clic elige la ciudad más poblada cercana. Desde PR #15 el mapa dibuja las **líneas de astrocartografía**
(MC, IC, AC, DC de Sol a Plutón) del instante, que se mueven con el tiempo, y desde PR #16 el **Espacio Local** de
la ciudad y la **línea central del eclipse solar** cercano con la sombra en movimiento. Desde PR #17 el rango de
fechas es **1200–2400** (ficheros `_12` de Swiss Ephemeris) y las cartas admiten **hora local media** (zona `LMT`)
y fechas introducidas en **calendario juliano**. Desde PR #18 País tiene una **biblioteca de 44 cartas fundacionales**
(fechas oficiales, hora no documentada → mediodía de hora local media): con una elegida, País es una bi-rueda de
tránsitos sobre ella con su propia vista **Ciclos**. Desde PR #19 rueda y tabla muestran la **Parte de la Fortuna** (también la del cielo en
movimiento con casas), la columna de **cazimi/combustión** y las **estrellas fijas** de la carta natal; los
prototipos de texto se han retirado y el formulario pide **horario de verano o estándar** para horas repetidas. Desde PR #20 el botón **Exportar** guarda la
ventana en PNG o la tabla de la vista (carta, Ciclos o Eclipses) en CSV, y desde PR #21/#23 el catálogo de lugares es el
**completo de GeoNames: 5 233 513 localidades** (las 490 654 con población conocida se cargan primero, en ~1 s). Desde
PR #25 la carta natal tiene un apartado propio para las **cuatro Estrellas Reales de Persia** (Aldebarán, Régulo,
Antares, Fomalhaut) y todos los módulos una vista **Estrellas** con las **1 117** estrellas y objetos de `sefstars.txt`
(orden, búsqueda, conjunciones ≤ 1° con la carta y la natal, exportable a CSV). El tiempo se mueve sobre un precálculo interpolado (`src/Core/Timeline`):
el bucle por frame no llama a Swiss Ephemeris y asigna **0 B** (medido en Godot en PR #4).
Desde PR #28 la rueda y la tabla son **interactivas** (el cuerpo bajo el puntero se resalta en las dos con sus
aspectos; un clic lo fija), el tiempo se maneja también con **teclado y rueda del ratón**, se reproduce **hacia atrás**
y el dibujo por frame cuesta ~3 veces menos. Desde PR #31 hay `README.md` (instalación y primeros pasos) y un manual de
uso con capturas en `docs/MANUAL.md`. El proyecto se publica bajo **AGPL-3.0** (`LICENSE-AGPL`). Desde PR #37 Personal tiene
un módulo de **Revolución solar** (carta fija del retorno del Sol a su longitud natal, en el lugar de nacimiento o
relocalizada, sola o sobre la natal) y, desde PR #38, uno de **Progresiones** secundarias (bi-rueda con el día progresado
sobre la natal y ASC/MC por arco solar). PR #39 cierra el proyecto: corrige las diferencias que las pruebas diferenciales
tenían anotadas (Alcabitius en el polo y la desviación de la luz junto al Sol en el precálculo) y da interfaz a la **revolución
lunar** (botones Sol / Luna en el módulo de revoluciones). PR #40 prepara la **publicación como código abierto**: paquetes
descargables para Linux, Windows y macOS (`tools/package.sh`), acciones de GitHub que los generan y los abren en los tres
sistemas, versión 1.0.0 y licencias de terceros completas.
Lugares y cartas ya no se editan en el Inspector: buscador país/ciudad sobre GeoNames, cartas natales guardadas en
`<perfil>/PolarisDelta/CNatales.db` (SQLite) y temas Oscuro / Claro / Noche.

### Estructura

| Ruta | Contenido |
|---|---|
| `Polaris Delta.csproj` | Proyecto Godot (`Godot.NET.Sdk/4.8.0`, `net10.0`). Excluye `src/Core/**`, `tests/**` y `tools/**`; referencia `src/Core` |
| `src/Core/PolarisDelta.Core.csproj` | C# puro, `SwissEphNet 2.8.0.2` y `Microsoft.Data.Sqlite 10.0.16` fijados con `PrivateAssets="compile"` (Presentation no puede llamarlos) |
| `src/Core/Ephemeris/` | `EphemerisService` (única instancia, lock, `OnLoadFile`, `swe_close`), `CalculationOptions`, `EphemerisException` |
| `src/Core/Astro/` | Modelos `readonly struct`, aspectos, Fortuna, dignidades, `CivilTime` (hora civil y hora local media `LMT`), `CivilZone` (zonas IANA al segundo), `J2000Ecliptic`, `JulianDate` (JD ↔ calendario sin asignar; juliano → gregoriano) |
| `src/Core/Modules/` | `ChartCalculator`, `WorldModule`, `PlaceModule` (País/Ciudad), `SolarReturn`, `LunarReturn`, `PersonalModule` (revoluciones solar y lunar, natal + tránsitos) |
| `src/Core/Progressions/` | `SecondaryProgressions` (día progresado = natal + edad/365,24219; MC natal + arco solar en longitud; casas con `swe_houses_armc` y la oblicuidad verdadera del día progresado; `TryApplyAngles` para el bucle por frame, sin Swiss Ephemeris ni asignaciones) y `ProgressedChart` |
| `src/Core/Returns/` | `ReturnSearch`: instante en que el Sol o la Luna vuelven a una longitud (Newton sobre Swiss Ephemeris, residuo < 0,001"), en tropical o sideral |
| `src/Core/Mundane/` | `FoundationChart` (fecha del documento, calendario, lugar GeoNames; carta a mediodía LMT) y `FoundationLibrary` (carga y validación de `data/mundane/foundations.tsv`, por país o clave) |
| `src/Core/Export/` | `CsvTable` (RFC 4180, números invariantes en ida y vuelta exacta, UTF-8 con BOM) |
| `src/Core/Cycles/` | `CycleSearch` (raíces de la fase sobre Hermite cúbico + refinado con Swiss Ephemeris, series por retrogradación), `CycleQuery`, `CycleEvent`, `CycleSearchResult`, `CycleSearchJob` (hilo de fondo con progreso y cancelación), `MundaneCyclePreset` (preselecciones de Mundial), `CycleTargetKind` e `IngressPoints` (referencias fijas: cuerpos y ángulos natales, comienzos de signo) |
| `src/Core/Timeline/` | `SkyTimeline` (ventana precalculada + interpolación; desde PR #15 también ascensión recta y tiempo sidéreo de Greenwich, `SiderealTimeSeries`), `StreamingSkyTimeline` (doble búfer con hilo de fondo; espera creciente tras fallos seguidos), `ChartFrame` (estado por frame preasignado), `SamplingSteps` |
| `src/Core/Eclipses/` | `EclipseSearch` (eclipses de un rango con `swe_sol_eclipse_when_glob`/`_where` y `swe_lun_eclipse_when`/`_how`, vía `EphemerisService`), `Eclipse` (tipo, contactos, magnitudes, Saros, lugar del máximo, Sol y Luna en el zodiaco), `EclipsePath` (línea central con `swe_sol_eclipse_where`), `EclipseKind`, `EclipseType` |
| `src/Core/AstroMap/` | `AstroCartography` (geometría de las líneas MC/IC y de horizonte a partir de AR, declinación y tiempo sidéreo), `AstroMapLines` (líneas de los cuerpos de un `ChartFrame` y, con un lugar, su Espacio Local; buffers preasignados), `LocalSpace` (acimut y círculos máximos) |
| `src/Core/Stars/` | `RoyalStars` (las cuatro Estrellas Reales: nombres y designaciones), `FixedStarCatalog` y `FixedStarEntry` (`sefstars.txt`: una entrada por designación, otros nombres, magnitud; órdenes por nombre y magnitud), `FixedStarSky` (posiciones de todo el catálogo en un instante y zodiaco, por número de registro), `FixedStarSkyWorker` (hilo de fondo; petición y recogida sin asignar), `StarConjunction` |
| `src/Core/Layout/` | `AngularSpread` (anti-solapamiento de glifos en anillo) |
| `src/Core/Geo/` | `PlaceCatalog` (carga y búsqueda sin acentos, filtro «ciudad, país», exónimos y resultados sin tope artificial; `PickNear` para el clic en el mapa), `PlaceEntry`, `CountryEntry`, `WorldOutline` y `OutlineKind` (polilíneas de costas y fronteras) |
| `src/Core/Storage/` | `SettingsFile` (ajustes: solo textos y enteros), `PrivateFiles` (permisos 0600/0700), `NatalChartStore` (SQLite, esquema versionado: v2 añade `dst_choice`), `SavedChart` (+ validación), `UserDataPaths`, `ChartStoreException` |
| `src/Presentation/` | `MainView` (escena raíz), `Wheel/ZodiacWheel2D`, `Tables/ChartTable2D`, `Theme/` (`InstrumentTheme`, `ThemePalette`, `ThemeKind`), `Places/` (`PlacePicker`, `PlaceCatalogLoader`), `Cycles/` (`CyclesPanel` en Tránsitos y, con `Mundane`, en Mundial; `CycleTable2D`, `CycleMap2D`), `Eclipses/` (`EclipsesPanel`, `EclipseTable2D`, `EclipseText`), `Stars/` (`StarsPanel`, `StarTable2D`, `StarSortOrder`: vista Estrellas), `Map/` (`WorldMap2D` capa base, `AstroMapOverlay2D` líneas y coordenadas bajo el puntero), `GeoData` (lee `data/` desde `res://` o junto al ejecutable), `Charts/NatalChartDialog`, `About/` (`AboutDialog`, `LicenseTexts`: licencias incrustadas en el ensamblado), `Export/CsvExport` (carta, Ciclos y Eclipses a `CsvTable`), `AppSettings`, `AppFiles` (carpetas `ephe` y `data` de un ejecutable exportado: junto a él o en `Contents/Resources` de una `.app`), `Text/` (`AstroText`, `CharFormat`, `TextCache`, `GlyphRun`: texto carácter a carácter sin maquetar, `DrawTimer`), `Selection/` (`ChartSelection`, `BodyRef`: cuerpo señalado y fijado, compartido por rueda y tabla), `Wheel/` además `WheelBackdrop2D` (fondo que solo se redibuja al cambiar su geometría), `WheelGeometry` y `WheelRings`, `GcVerifier`, `EphemerisHost` (autoload) |
| `scenes/` | `Main.tscn` (única escena; los prototipos de texto se retiraron en PR #19) |
| `ephe/` | `sepl_12`, `semo_12`, `seas_12` (1200–1800), `sepl_18`, `semo_18`, `seas_18` (1800–2400), `sefstars.txt`, `swe_deltat.txt`, `seasnam.txt` |
| `data/geo/` | `cities.tsv.gz` (490 654 localidades con población conocida y capitales, GeoNames CC BY 4.0, 12 MB), `cities-extra-1..3.tsv.gz` (4,7 M localidades sin población registrada, 28–29 MB cada uno), `countries.tsv` (248 países, nombres CLDR, capital PPLC), `world.tsv.gz` (1821 polilíneas de Natural Earth 1:50m, dominio público, 352 KB), `LEEME.md` (fuentes y licencias) |
| `data/tz/` | `zones.tsv.gz`: cambios de desfase de 599 zonas IANA 2026f, al segundo y con la historia anterior a 1970 (49 KB, dominio público) |
| `data/mundane/` | `foundations.tsv`: 44 cartas fundacionales de 41 países (1707–1993) con fecha oficial, documento y lugar de GeoNames; criterios en la cabecera |
| `tools/DiffFuzz/` | Pruebas diferenciales con entradas aleatorias: oráculo en C (`oracle.c`, libswe 2.10.03), generadores por función, y `app.py`, que arranca la aplicación real y compara su CSV. Resultados en `docs/VERIFICACION.md` |
| `tools/` | `build_places.py` (genera `data/geo` de forma determinista), `build_world_outline.py` (genera `world.tsv.gz`), `build_fonts.py` (genera `fonts/`), `ApiMap/` (genera `docs/API_MAP.md` con Roslyn) |
| `README.md`, `docs/MANUAL.md`, `docs/img/` | Presentación e instalación, manual de uso y sus capturas (`tools/capture_docs.sh`; `docs/.gdignore` evita que Godot las importe) |
| `LICENSE-AGPL`, `ephe/LICENSE-SWISSEPH.txt`, `licenses/` | Licencia del proyecto (AGPL-3.0), aviso de Swiss Ephemeris (acompaña a toda copia) y licencias de SwissEphNet, SQLitePCLRaw, las fuentes y Unicode CLDR |
| `fonts/` | `JetBrainsMono-Regular.ttf` 2.304 sin modificar y `PolarisDeltaSymbols.ttf` (23 KB, 281 caracteres de Noto Sans), ambas SIL OFL 1.1 |
| `export_presets.cfg`, `tools/package.sh`, `.github/workflows/` | Exportación de Linux, Windows y macOS; paquetes descargables en `dist/` (programa, `ephe/`, `data/`, licencias, `LEEME.txt` con el commit); acciones **Tests** (`dotnet test`) y **Paquetes** (genera, abre en los tres sistemas y deja un borrador de versión con una etiqueta `v…`) |
| `CONTRIBUTING.md` | Cómo avisar de un error o proponer un cambio |
| `SECURITY.md`, `SHA256SUMS` | Modelo de amenazas, reglas y auditoría de seguridad; sumas de los binarios del repositorio |
| `docs/API_MAP.md` | Mapa generado de cada script: tipos, miembros no privados y firmas de métodos con su línea |
| `tests/PolarisDelta.Core.Tests/` | xUnit, 397 tests; `ReferenceData.cs`, `CycleReferenceData.cs`, `EclipseReferenceData.cs` y `AstroMapReferenceData.cs` generados con `tests/tools/generate_reference.py` (swetest), `generate_cycles_reference.py`, `generate_eclipse_reference.py` y `generate_astromap_reference.py` (pyswisseph 2.10.03); `EarlyReferenceData.cs` (`generate_early_reference.py`) y `EarlyCycleReferenceData.cs` (`generate_cycles_reference.py --early`) para 1200–1800; `FoundationReferenceData.cs` (`generate_foundation_reference.py`); `StarReferenceData.cs` (`generate_stars_reference.py`, un proceso por bloque) |
| Usuario | `<perfil>/PolarisDelta/CNatales.db` (cartas) y `settings.cfg` (tema, país, ciudad y carta elegidos) |

### Verificación

- **Lo demostrado en ejecución real**, con cifras, límites y cómo repetirlo: [docs/VERIFICACION.md](docs/VERIFICACION.md).
- `dotnet test tests/PolarisDelta.Core.Tests`: 397/397 (PR #39 añade 12: Alcabitius en el polo, la luz junto al Sol y la revolución lunar; PR #38 añade 9: progresiones secundarias; PR #37 añade 12: revolución solar; PR #36 añade 68: muestra fija del fuzzing, un test por fallo encontrado y
  límites que la mutación mostró sin cubrir; PR #35 añade 12: ficheros manipulados, permisos y SHA-256; PR #33 añade 5: Eris; PR #31 añade 1: clic en el mapa frente al recorrido completo; PR #28 añade 2: ventana corta síncrona con la completa en
  segundo plano y `Dispose` sin espera; PR #25 añade 5: catálogo de estrellas, lista completa frente
  a Swiss Ephemeris C, Estrellas Reales en la carta e hilo de fondo; PR #13 añade 6: eclipses; PR #14 añade 3: contorno del
  mundo y clic en el mapa; PR #15 añade 8: astrocartografía; PR #16 añade 3: Espacio Local y trayectoria de eclipses;
  PR #17 añade 31: 1200–1800, hora local media y calendario juliano; PR #18 añade 5: biblioteca fundacional; PR #19 añade 4: Fortuna y estrellas en `ChartFrame`, horas ambiguas
  y migración del esquema 1; PR #20 añade 3: CSV y espera del precálculo; PR #21 añade 4: pueblos pequeños y capitales PPLC; catálogo completo en fragmentos, índices
  conservados y aldeas sin población).
  - Progresiones secundarias frente a Swiss Ephemeris C 2.10.03 (`ProgressionReferenceData`,
    `generate_progressions_reference.py`: las 5 natales ficticias de las revoluciones, edades 0 a 120, tropical y Lahiri,
    Placidus, Koch, signos enteros y Regiomontano; 120 cartas): Sol a Plutón en el día progresado < 0,004", ASC, MC y
    cúspides < 0,001" frente a `swe_houses_armc`. El camino por frame (`TryApplyAngles` sobre `SkyTimeline`, 0 B) se aparta
    del exacto < 0,002" en ASC y MC; la oblicuidad interpolada, < 0,003". Dentro de los círculos polares da los mismos
    ángulos que Swiss Ephemeris (480 comparaciones; en 69 C devuelve el medio cielo opuesto al que culmina). `tools/DiffFuzz`,
    dominio `progresiones`: 36 000 casos al azar (10 sistemas de casas, 19 ayanamsas, latitudes hasta el polo), ASC y
    cúspides 0,13", MC 0,0005", día progresado exacto.
  - Revolución solar frente a Swiss Ephemeris C 2.10.03 (`ReturnReferenceData`, `generate_returns_reference.py`: 5 cartas
    ficticias de 1650 a 2001, edades 0 a 149, tropical y Lahiri, 30 retornos): instante frente a `swe_solcross_ut`
    (algoritmo independiente) < 0,001 s; Sol a Plutón en ese instante < 0,003"; ASC y MC Placidus en el lugar natal y en
    otro < 0,001" (tolerancia 1"); residuo del Sol < 0,000001". 30 retornos de la Luna frente a `swe_mooncross_ut`:
    < 0,008 s. El retorno sideral llega ~19,7 min más tarde por año de edad. `JulianDayUtToUtc` es la inversa de
    `UtcToJulianDayUt` (2000 instantes, < 0,1 ms). `ChartFrame.CopyOver` da los aspectos de `CrossAspects` y asigna 0 B.
    `tools/DiffFuzz`, dominio `revoluciones`: 36 000 casos al azar, instante < 0,008 s, MC 0,12", ASC 0,40" (hasta 60° de
    latitud). Un retorno de febrero de 1800 destapó que `swe_solcross_ut` se desvía 0,07 s si la búsqueda cruza de fichero.
  - Eris frente a Swiss Ephemeris C 2.10.03 (`ErisReferenceData`, 13 fechas de 1201 a 2399, `generate_eris_reference.py`):
    longitud tropical y Lahiri, latitud, declinación y velocidad < 1"; y frente a 5 fechas (1900–1948) de la efeméride
    publicada por Astrodienst, iguales dentro de su redondeo (1').
  - Estrellas fijas frente a Swiss Ephemeris C 2.10.03 (`StarReferenceData`, 307 posiciones, `swe_fixstar2_ut` por
    designación en pyswisseph frente a la aplicación, que recorre los registros por número): las cuatro Reales en
    1201, 1500, 1900, 2026 y 2399 en tropical y Lahiri, una de cada 5 designaciones en 2026 y una de cada 25 en 1500
    Lahiri. Longitud máx. 0,14", latitud y declinación < 0,001" (tolerancia 1"). Las 1 117 designaciones se calculan
    en los 10 casos (ninguna «no disponible»); las Reales de la carta (por nombre) coinciden con las de la lista.
  - Fortuna en `ChartFrame` igual que la de `ChartCalculator` (carta copiada, diurna y nocturna) y la del cielo
    interpolado < 1" frente al cálculo directo en 50 instantes, sin asignar.
  - Cartas fundacionales frente a Swiss Ephemeris C 2.10.03 (`FoundationReferenceData`, 44 cartas): por el mismo
    camino que la interfaz (mediodía LMT → UTC → carta natal), Sol a Plutón tropical y Lahiri < 1" (máx. 0,15"), ASC y
    MC Placidus < 1", JD < 0,01 s; la fecha juliana de 1707 se convierte con `swe_utc_to_jd(..., JUL_CAL)`. Cada lugar
    coincide con su entrada de GeoNames del catálogo. Ciclos sobre ellas (retorno de Plutón de EE. UU. 2022, triple;
    Saturno sobre el Sol de la Constitución de 1978, 2026–2036) frente a un barrido independiente: < 1".
  - 1200–1800 frente a Swiss Ephemeris C 2.10.03 (pyswisseph, ficheros `_12`): 5 cartas de 1201 a 1799 con
    posiciones tropicales, Lahiri y Luna topocéntrica y casas Placidus, Regiomontanus y signos enteros, < 1"; ciclos
    Júpiter–Saturno 1201–1400, 1400–1600 y 1600–1799 e ingresiones cardinales del Sol 1492–1500 en Lahiri, < 1";
    una búsqueda 1700–1850 que cruza el cambio de fichero da los mismos 8 eventos; eclipses 1795–1805 con máximos a
    < 0,5 s (las tablas de ΔT de 2.08 y 2.10 difieren ~0,3 s); precálculo en 1650 (Lahiri) y 1800 (Plutón con 1"
    por el salto de 0,63" de la propia efeméride entre ficheros, igual en C). Cambiar de fichero y volver da las
    mismas posiciones que un servicio recién abierto (< 0,05"); Júpiter el 1800-01-01 frente a C: 84,52707119°.
  - Hora local media: Madrid (−3,70°) = UT + 14 min 48,6 s; Pekín (116,39723°) → 04:14:24,6648 UTC. Juliano →
    gregoriano: 1492-10-12 → 10-21, 1582-10-04 → 10-14, 1700-02-29 → 03-11, 1752-09-02 → 09-13, 1200-02-29 →
    03-07, y JD iguales a `swe_julday` con `SE_JUL_CAL`.
  - Astrocartografía frente a Swiss Ephemeris C 2.10.03 (`AstroMapReferenceData`, 270 líneas: Sol a Plutón en
    2026, 1902 y 2350, latitudes −60° a 60°), calculada sin la fórmula del ángulo horario: MC = AR − ARMC de
    `swe_houses_ex` en Greenwich; AC/DC = raíces de la altura verdadera de `swe_azalt`. Máx. 0,07" en longitud
    geográfica con muestras exactas y con el precálculo interpolado (tolerancia 1"). Las curvas cumplen altura 0
    (< 1e-9) y se cierran en el límite circumpolar; `AstroMapLines.Compute` asigna 0 B.
  - Espacio Local frente a `swe_azalt` (150 casos: 5 ciudades de −34° a 64° × Sol a Plutón × 3 instantes, con el
    precálculo): acimut máx. 0,08", altura 0,03" (tolerancia 1"); los círculos máximos salen con ese rumbo y pasan
    por el antípoda. Línea central de 4 eclipses (total 2024 y 2026, anular 2023, híbrido 2023) frente a
    `swe_sol_eclipse_where` cada 10 min: 0,42 km llamando a SwissEphNet y 0,46 km interpolando la trayectoria
    (tolerancia 1 km); un eclipse parcial no tiene línea.
  - Eclipses 2000–2050 frente a Swiss Ephemeris C 2.10.03 (226: 113 solares y 113 lunares): mismo tipo, centralidad
    y Saros; máximo |Δt| 0,009 s (tolerancia 0,1 s); contactos ≤ 2,4 s (tolerancia 5 s: los penumbrales y rasantes
    están mal condicionados); magnitudes < 1e-4; lugar del máximo ≤ 1,9 km (tolerancia 3 km). Además, 2017-08-21,
    2024-04-08 y el lunar 2022-11-08 frente a los valores publicados por la NASA (< 60 s, < 0,1°).
  - Estaciones sin cruce frente a Swiss Ephemeris C 2.10.03 (`StationCases`, 3 casos: Marte sobre los 10 puntos
    natales 2026–2040, Mercurio en Lahiri 2026–2030 y el par Mercurio–Júpiter 2020–2030 con orbe 2°; barrido
    independiente de la velocidad relativa con pyswisseph): mismos eventos, distancia al aspecto < 1" e instante
    < 1 min (hoy < 3 s).
  - Referencias fijas frente a Swiss Ephemeris C 2.10.03 (`FixedCases`, 5 casos): ingresiones cardinales del Sol
    2020–2030 en tropical y 2020–2025 en Lahiri comparadas con `swe_solcross_ut` (algoritmo independiente), ingresos
    de signo de Marte 2026–2028 (triple en Virgo por la retrogradación) y Júpiter/Saturno sobre ASC/MC natales
    (`swe_houses_ex`, Madrid 1902) en tropical y Lahiri: mismos eventos, < 1", residuo < 0,001".
  - Ciclos frente a Swiss Ephemeris C 2.10.03 (9 casos: Júpiter–Saturno 1980–2022, Urano–Plutón 2011–2016,
    Venus–Sol, retorno de Saturno de la carta de ejemplo 1902 en tropical y Lahiri, Júpiter → Sol natal, Marte →
    Luna natal y, desde PR #10, las 14 grandes conjunciones 1801–2000 y Saturno–Neptuno 1900–2000 en Lahiri):
    mismos eventos y |Δt| · velocidad de la fase < 1"; residuo del refinado < 0,001".
  - Núcleo frente a `swetest` (Swiss Ephemeris C 2.10.03): posiciones 0,52", casas 0,14" (sin cambios).
  - Precálculo frente a `EphemerisService` directo en 400 instantes aleatorios por caso (tropical, Lahiri,
    Fagan/Bradley, topocéntrico, 1850/2003/2026/2350; casas en 3 latitudes × 10 sistemas × trop/sid):
    posiciones ≤ 0,03" salvo Neptuno 1850 (0,24"; era la desviación de la luz junto al Sol, afinada en PR #39) y Lilith
    osculadora (0,44"); casas ≤ 0,07" (60° N); velocidades ≤ 0,94"/día (Lilith osculadora: 56"/día, serie con
    cambios bruscos de pendiente).
- Zero-GC: `Evaluate_does_not_allocate` y `Streaming_prefetches_in_background_without_allocating_on_caller_thread`
  (0 B). En Godot: `godot --headless --path . -- --verify-gc` recorre 8 tramos (Mundial trop/sid a 7 días/s,
  arrastre del deslizador, País, Ciudad topocéntrica, Tránsitos a 7 y 30 días/s, Natal) y mide el hilo principal
  por frame (`_Process` + `_Draw` + señales): **0 B en todos**, sin frames en espera. PR #9 añade un noveno tramo,
  «Tránsitos · Ciclos · 7 días/s» (tabla y mapa con 50 pares y resultados, cursor y evento siguiente moviéndose), y
  PR #10 un décimo, «Mundial · Ciclos · 7 días/s» (10 pares Júpiter–Plutón, ±20 años), y PR #13 un undécimo,
  «Mundial · Eclipses · 7 días/s» (tabla de 20 años con la marca del eclipse siguiente moviéndose), y PR #14 un
  duodécimo, «Ciudad · Mapa · 1 día/s» (rueda en marcha junto al mapa; desde PR #15 con las 40 líneas de
  astrocartografía recalculadas y redibujadas en cada frame; desde PR #16 «Ciudad · Mapa, EL y eclipse · 1 h/s», con
  Espacio Local y la sombra del eclipse del 12-08-2026 recorriendo su línea), y PR #18 un decimotercero, «País ·
  fundación · Ciclos · 7 días/s» (bi-rueda sobre EE. UU. 1776 con la vista Ciclos), y PR #25 dos más: «Tránsitos ·
  Estrellas · 7 días/s» (lista de 1 117 con las conjunciones de tránsitos y natal recalculadas en cada frame) y
  «Natal · Estrellas (cálculo de fondo)», que comprueba además que la lista pidió y recogió del hilo de fondo las
  posiciones del instante natal: **15 tramos**. PR #37 añade «Revolución solar · sobre natal»: **16 tramos**. PR #38 añade «Progresiones · 30 días/s»: **17 tramos**.
- CSV: `-- --export-csv=ruta.csv` con los mismos argumentos que las capturas guarda la tabla de la vista y sale.
- Capturas: `-- --screenshot=ruta.png --module=transits|world|city|country|natal|solarreturn [--return-year=2026] [--return-over-natal] [--return-relocated] [--foundation=us-1776] [--cycles|--eclipses|--stars|--stars-conjunctions|--map [--local-space]] [--jd=…] [--sidereal] [--theme=night|light|dark]`
  (con pantalla o `xvfb-run`). Con `--cycles` busca de forma síncrona y elige el primer evento posterior al instante.
- PR #8: `--verify-gc` ejecutado con **Godot 4.8 estable** (mono, Linux, `--headless`) antes y después de los
  cambios: 0 B en los 8 tramos y 0 frames en espera. `--verify-gc` no carga el catálogo de lugares.

### Limitaciones conocidas

- **SwissEphNet asigna ~7 KB por `swe_calc_ut`:** resuelto para el bucle por frame con el precálculo; las
  asignaciones ocurren al construir ventanas (acción del usuario o hilo de fondo).
- **Ventanas:** Mundial/Tránsitos ±60 días, País ±10, Ciudad ±7 (las casas se muestrean cada 2,5 min). A más de
  ~30 días/s en Ciudad el hilo de fondo puede no llegar a tiempo: la rueda se queda en el último frame hasta que
  la ventana está lista.
- **Velocidad topocéntrica:** la de Swiss Ephemeris difiere hasta ~20"/día de la derivada real de sus posiciones;
  el precálculo usa la derivada numérica (y los tests comparan con ella).
- **Delta T:** SwissEphNet porta Swiss Ephemeris 2.08; se corrige con `ephe/swe_deltat.txt` (2.10.03). Actualizar
  ese fichero cada año con IERS.
- **Eris:** se muestra sin aspectos (como Lilith y el nodo medio). Si falta `ephe/ast136/s136199.se1` se informa como "No calculado".
- **Exportar:** PNG de la ventana completa (al tamaño de la ventana; sin PDF). El CSV usa coma como separador y punto
  decimal (formato técnico); en una hoja de cálculo en español puede hacer falta «Importar» indicando el separador.
- **Exportación:** en builds exportadas `EphemerisHost` busca `ephe/` junto al ejecutable (no dentro del .pck).
- **Zona horaria:** tabla propia `data/tz/zones.tsv.gz` (IANA 2026f, incrustada, igual en todos los sistemas). Regenerarla con
  `tools/build_zones.py` cuando IANA cambie las reglas de algún país; las futuras valen hasta 2400 con las reglas de hoy.
- **Catálogo de lugares:** completo, 5 233 513 localidades en 86 MB + 12 MB comprimidos (el repositorio crece ~98 MB).
  Carga en dos fases en segundo plano: principal (490 654) ~1,1 s y ~93 MB; completo ~10 s más y ~950 MB de memoria
  retenida (pico ~1,9 GB durante la carga). Búsqueda en el completo ~120–130 ms por pulsación (principal ~15 ms).
  Los selectores muestran como mucho 100 000 resultados.
- **Lugares:** el catálogo no trae altitud (ciudad y natal usan 0 m salvo que se edite; efecto topocéntrico
  < 0,1") ni nombre de región: homónimos de un mismo país se distinguen por coordenadas en la lista. País usa
  las coordenadas y la zona de su capital.
- **Cartas fundacionales:** solo fechas oficiales (acta, ley o proclamación) sin datos de compilaciones con autor;
  la hora no consta y se usa mediodía de hora local media, así que casas, ángulos y Luna (±6,5°) son orientativos y
  la vista Ciclos de País no ofrece ASC/MC. El lugar es donde se firmó o proclamó el acto, o la capital si entró en
  vigor sin acto propio. No se pueden añadir cartas propias desde la interfaz (se edita el `.tsv`); las cartas
  natales guardadas sirven para fundaciones con hora conocida (zona `LMT` si hace falta).
- **Horas ambiguas:** el formulario de cartas pide «horario de verano / estándar» cuando la hora se repite y lo guarda
  (`dst_choice`). El campo de fecha de la barra de tiempo resuelve una hora repetida como horario estándar.
- **Estrellas fijas:** en la tabla de la carta natal simple, las cuatro Reales de Persia y `PersonalModule.DefaultFixedStars`
  (Algol, Spica); en bi-rueda el espacio de la tabla es para los aspectos (la vista Estrellas sí sirve). Conjunción
  con orbe ≤ 1° en longitud, fijo. La vista Estrellas recalcula las posiciones (~0,1–0,3 s y ~90 MB asignados en el
  hilo de fondo por SwissEphNet) cuando el tiempo se detiene; al reproducir conserva las del último cálculo (las
  estrellas se mueven < 1" al día) y la cabecera lo indica en ámbar. `sefstars.txt` es el de 2018 (Swiss Ephemeris
  2.10); trae algunos puntos de referencia (polo galáctico, 0° J2000, «Test») que se listan sin magnitud. SwissEphNet no
  encuentra ~110 objetos por designación (`,PSRB1257+12`), por eso la lista va por número de registro.
- **Exportación:** `data/geo/*` no son recursos de Godot: incluirlos en el filtro de exportación o copiarlos junto
  al ejecutable. SQLite usa el binario nativo `e_sqlite3` de `SQLitePCLRaw.bundle_e_sqlite3` (por RID).
- **Ciclos:** las series se numeran dentro del rango (si una serie empieza antes de «Desde», su primera pasada
  visible figura como 1). Sol, Mercurio y Venus entre sí no forman series (su fase no da la vuelta). Con la Luna y
  rangos largos se devuelven los primeros 50 000 eventos. Búsqueda de 5 años con los 10 cuerpos × 10 natales y
  pares entre tránsitos: ~2,3 s; 100 años: ~10 s (hilo de fondo, cancelable). Las búsquedas deben empezar después de
  1200 y antes de 2400 (bordes de los ficheros; la interfaz admite 1201–2399).
- **Ficheros de 600 años en SwissEphNet:** cambiar de `sepl_12` a `sepl_18` dentro del mismo proceso lanzaba
  `IndexOutOfRangeException` o, peor, devolvía posiciones corruptas en silencio (Luna 36" en el borde).
  `EphemerisService` reabre Swiss Ephemeris (`swe_close` + ruta + `tid_acc`, restaurando modo sideral y
  topocéntrico) al cambiar de bloque y alrededor de 1800-01-01; las búsquedas de eclipses que cruzan el borde se
  reanudan desde él. Coste: una reapertura por cambio de bloque (no ocurre en el bucle por frame).
- **Plutón en 1800-01-01:** salto de 0,63" entre `sepl_12` y `sepl_18` (inherente a los ficheros, igual en C).
- **Aceleración de marea:** SwissEphNet usaba −25,58"/siglo² (2.08); se fija −25,936 (DE441) para que ΔT antes de
  1800 coincida con Swiss Ephemeris 2.10.
- **Calendario:** toda la aplicación usa el gregoriano proléptico (fechas ISO 8601). En el formulario de cartas se
  puede escribir la fecha en juliano (casilla); se guarda convertida. La zona `LMT` (hora local media) da
  UT = local − longitud × 240 s/°; no hay tablas históricas de hora oficial anteriores a las de IANA.
- **Astrocartografía:** líneas *in mundo* geocéntricas (AR y declinación reales del cuerpo, horizonte geométrico sin
  refracción ni paralaje); no hay variante zodiacal (latitud eclíptica 0). Cerca del límite circumpolar las curvas AC
  y DC se unen y pueden recorrer el borde polar del mapa. Rótulos con anti-solapamiento desde PR #30.
- **Eclipse en el mapa:** se muestra el eclipse solar con máximo a ±15 días del instante, elegido al mostrar el mapa,
  saltar, dar un paso o pausar (no durante la reproducción). Solo la línea central: SwissEphNet 2.8 no da los
  límites de la umbra ni de la penumbra. Un eclipse parcial muestra solo el lugar del máximo.
- **Mapa:** proyección equirectangular con zoom (×1–×32) y desplazamiento desde PR #29, sin envolver el antimeridiano; el clic elige la ciudad más poblada en un
  radio de ~12 px (mínimo 5 km) o, si no hay ninguna, la más cercana.
- Glifos: fuentes incluidas en `fonts/` desde PR #34.

### Cierre del proyecto (2026-12-30)

Con PR #39 el proyecto queda cerrado: todo el alcance de `CLAUDE.md` está en `master`, las pruebas diferenciales no dejan
ninguna diferencia anotada y la revolución lunar tiene interfaz. PR #40 lo deja listo para publicarse. Lo que no se ha hecho:

- **Publicar:** hacer público el repositorio y publicar la primera versión son decisiones del autor (pasos abajo).
- **Windows y macOS sin probar a mano:** la acción **Paquetes** abre los paquetes en Windows Server y macOS (Apple Silicon) de GitHub y los dos arrancan, encuentran `ephe/` y guardan la captura de Tránsitos, pero nadie los ha manejado aún en un equipo real (ratón, teclado, HiDPI, diálogos de fichero, el aviso de Gatekeeper).
- Los paquetes no llevan firma de desarrollador (Windows y macOS avisan al abrirlos; el README explica cómo seguir).
  Firmarlos exige certificados de pago (Apple Developer, firma de código de Windows).
- Las ampliaciones opcionales de «Planificación futura» (direcciones de arco solar, aspectos con estrellas fijas, horas
  rectificadas de las cartas fundacionales).

Pasos para publicar (en este orden):

1. Fusionar PR #40.
2. En GitHub, **Settings → General**: renombrar el repositorio a `PolarisDelta` (README, «Acerca de», `LEEME.txt` de los
   paquetes y `CONTRIBUTING.md` enlazan `github.com/MonshouNoMarth/PolarisDelta`; con otro nombre hay que cambiar
   `SourceUrl` en `AboutDialog`, `source_url` en `tools/package.sh` y los enlaces) y **Change visibility → Public**.
   Al hacerlo público se publica todo el historial y los PRs; revisado: sin secretos ni correos personales.
3. En **Settings → Security**, activar «Private vulnerability reporting» (lo que indica `SECURITY.md`).
4. Crear la etiqueta `v1.0.0` sobre `master` (`git tag v1.0.0 && git push origin v1.0.0`): la acción **Paquetes** deja un
   borrador en **Releases** con los tres paquetes y `SHA256SUMS.txt`. Revisarlo y pulsar **Publish release**.

### Hoja de ruta (completada)

Orden acordado el 2026-12-20 (auditoría de huecos frente al alcance de `CLAUDE.md`). Un PR por paso salvo indicación.

1. ~~**Ciclos en Mundial** (conjunciones mayores y ciclos planetarios)~~ — hecho en PR #10.
2. ~~**Objetivos fijos en Ciclos:** ingresiones y ASC/MC natales~~ — hecho en PR #11.
3. ~~**Estaciones** que tocan el aspecto sin cruzarlo~~ — hecho en PR #12.
4. ~~**Eclipses** solares y lunares: búsqueda y lista con salto al instante~~ — hecho en PR #13.
5. ~~**Mapa del mundo** (`WorldMap2D`, costas de Natural Earth preprocesadas en `data/`)~~ — hecho en PR #14.
6. ~~**Astrocartografía** (líneas ASC/DSC/MC/IC)~~ — hecho en PR #15. ~~**Espacio Local** y **trayectoria de
   eclipses** sobre el mapa~~ — hecho en PR #16.
7. ~~**Efemérides 1200–1800**, hora local media y fechas julianas~~ — hecho en PR #17. ~~**Biblioteca de cartas
   fundacionales** (solo fechas oficiales; hora desconocida = mediodía local medio) y **ciclos sobre ellas**~~ — hecho
   en PR #18.
8. ~~**Fortuna, estrellas fijas y dignidades** en la escena principal, retirar los prototipos de texto y selector de
   horas ambiguas~~ — hecho en PR #19.
9. ~~**Exportación** PNG/CSV y **robustez** de la auditoría (*backoff* de `StreamingSkyTimeline`; aspectos cortados
   en silencio)~~ — hecho en PR #20 (PDF aparte). ~~**Catálogo completo** de ciudades~~ — PR #21 y #23: 5 233 513 localidades
   (decisión: completo), cargadas en dos fases.
10. Ampliación de Personal: ~~revolución solar~~ — hecho en PR #37. ~~Progresiones secundarias~~ — hecho en PR #38.
    ~~Revolución lunar~~ — hecho en PR #39. Sin hacer: direcciones de arco solar.

Fuera de orden: `sefstars.txt` actualizado. ~~Eris~~ — hecho en PR #33. ~~Estrellas Reales de Persia y lista completa
de estrellas~~ — hecho en PR #25.

### Planificación futura (ampliaciones opcionales)

Anotado el 2026-12-20, con todo el alcance de `CLAUDE.md` ya en `master`. Sin orden ni compromiso; recomendado
empezar por la primera.

1. **Técnicas predictivas** (paso 10): ~~revolución solar~~ (PR #37), ~~progresiones secundarias~~ (PR #38), ~~revolución lunar~~ (PR #39) y
   direcciones de arco solar.
2. **Aspectos con estrellas fijas:** hoy solo la conjunción (`StarConjunction`); añadir oposición, cuadratura y el
   resto de aspectos mayores con su orbe.
3. ~~**Zoom y desplazamiento en el mapa**~~ — hecho en PR #29.
4. **Horas rectificadas en las cartas fundacionales:** las 44 usan mediodía de hora local media; añadir horas
   alternativas con su fuente, sin sustituir la fecha oficial.

Comprobado: **Espacio Local** y **trayectoria de eclipses** en el mapa ya existen (PR #16: `src/Core/AstroMap/LocalSpace`,
línea central del eclipse solar en `AstroMapOverlay2D`); no son trabajo pendiente.

## PRs recientes

- **PR #40 — Publicación como código abierto:** `export_presets.cfg` (Linux x86-64, Windows x86-64, macOS universal) y
  `tools/package.sh`, que genera en `dist/` un paquete por sistema con el programa, `ephe/`, `data/`, `licencias/` y un
  `LEEME.txt` con la dirección del código y el commit (la AGPL obliga a ofrecerlo), más `SHA256SUMS.txt`; comprueba antes
  `SHA256SUMS` y no empaqueta con cambios sin confirmar. `AppFiles` localiza `ephe/` y `data/` junto al ejecutable o en
  `Contents/Resources` de la `.app` de macOS, que se firma sin identidad con rcodesign 0.29.0 después de añadirlas (sin
  firma, un Mac con Apple Silicon no la abre). Acciones de GitHub: **Tests** (`dotnet test` en cada PR y en `master`) y
  **Paquetes** (con una etiqueta `v…` o a mano: tests, paquetes, apertura en Linux, Windows y macOS con captura de
  Tránsitos y borrador de versión; no publica nada). Versión `1.0.0` (`config/version`), visible en «Acerca de»; icono
  propio en lugar del de Godot. Licencias: la AGPL-3.0 ya estaba; se añade el texto de la Unicode License v3 (nombres de
  países de CLDR), incrustado y en «Acerca de», y el README aclara la licencia de las cartas fundacionales y qué
  herramientas no se distribuyen. README con la descarga de paquetes y los avisos de Windows y macOS; `CONTRIBUTING.md`;
  filas nuevas en «Problemas frecuentes»; se borra `nuevo2.txt`. Cambia la decisión de PR #32 (no distribuir binarios).
  Verificado: 397/397 tests; no cambia ningún cálculo ni el dibujo por frame (no se repite `--verify-gc`); paquete de
  Linux descomprimido en una carpeta limpia y abierto 10 veces (Tránsitos, Ciudad y «Acerca de»); acción **Paquetes** en verde en este PR:
  el paquete de Windows y el de macOS arrancan en los ejecutores de GitHub y guardan la captura de Tránsitos (333 KB y
  331 KB, como la de Linux, 374 KB; no se han podido descargar para mirarlas), y `codesign --verify --deep --strict` da la
  `.app` por válida. Dos arreglos por el camino: `Streaming_backs_off_after_persistent_prefetch_failures` exigía más de 50
  frames simulados en 600 ms y en los ejecutores no se llegaba (ahora compara frames e intentos), y rcodesign toma como
  configuración las variables de entorno `RCODESIGN_…` (las de la acción se llaman `APPLE_CODESIGN_…`).
  Observado una vez en 28 arranques con captura desde el editor: violación de segmento al salir, después de guardar la
  captura; no se ha podido repetir ni en `master` ni en el paquete.
- **PR #39 — Cierre: las diferencias pendientes de las pruebas diferenciales:** las 9 de la semilla 2 (PR #37) y la de la
  semilla 1 (PR #38) eran dos fallos de la aplicación. (1) **Alcabitius en el polo geográfico:** a ±90° exactos el coseno del
  semiarco del Ascendente se sale de [−1, 1] por redondeo; Swiss Ephemeris 2.10 lo acota y SwissEphNet 2.8 devolvía NaN en las
  ocho cúspides intermedias. `EphemerisService` detecta el NaN y da las del caso acotado (`Ephemeris/Alcabitius`), con
  `swe_houses_ex` y con `swe_houses_armc`. (2) **Desviación de la luz junto al Sol:** cuando un planeta pasa por detrás del
  Sol, Swiss Ephemeris cambia su posición hasta 3,5" en horas, y el precálculo (una muestra cada 2 días en los lentos) se
  apartaba hasta 8,5" del cálculo directo (Urano 1901, Neptuno 2002; 3,8" en el caso del fallo, Neptuno 1839). `BodySeries`
  vuelve a muestrear cada 45 minutos los intervalos a menos de 2° del Sol (Mercurio a Plutón y Eris; buffers preasignados):
  máximo 0,13" en 56 ventanas con conjunciones, geocéntrico y topocéntrico; ~16 ms más por ventana de 120 días con
  conjunciones, en el hilo de fondo. Lo que se anotó como «saltos de los `.se1` entre segmentos» (Neptuno 1850) era esto.
  Además: el informe de `DiffFuzz` mostraba sin ejemplo los fallos con error NaN; capturas 08 y 16 del manual rehechas con la
  barra actual (la 07 es un recorte del formulario y no había cambiado). Verificado: 394/394 tests (9 nuevos en
  `FuzzingRegressionTests`); pasadas completas de `tools/DiffFuzz` con las semillas 1, 2 y 3 (666 600 consultas): 0 fallos (antes, 1 y 9 con las dos primeras); `tools/DiffFuzz/app.py` 208 arranques
  (semillas 1 y 2), 17 155 valores, 0 fallos; `--verify-gc` 0 B por frame en los 17 tramos, sin frames en espera (el dibujo
  no se toca). Sin probar en Windows ni macOS.
  **Revolución lunar** (mismo PR): el módulo «Rev. solar» pasa a llamarse «Revoluc.» y lleva dos botones, **Sol** y **Luna**.
  Con Luna muestra la revolución lunar en curso en el instante de pantalla; `◀` `▶` pasan a la anterior y la siguiente y una
  fecha escrita (AAAA-MM-DD) elige la que está en curso ese día. Relocalizada, Sobre natal, Estrellas y exportación, como en
  la solar. Núcleo: `PersonalModule.LunarReturn` (número de vueltas desde el nacimiento) y `LunarReturnIndexAt` (la revolución
  en curso en un instante), sobre `ReturnSearch`; `LunarReturn` es el modelo. `MainView.SolarReturn.cs` guarda un instante
  ancla (`_lunarAnchorJd`), no un número, para que cambiar de carta natal no deje una fecha absurda. Verificado: 397/397 tests
  (3 nuevos: las 30 cartas frente a `swe_mooncross_ut`, < 1 s; 400 vueltas seguidas sin saltos; relocalización y errores);
  `tools/DiffFuzz` `revoluciones` con el caso nuevo «lunar completa», semillas 1 a 3 a escala 4 (36 000 casos): 0 fallos,
  instante ≤ 0,008 s; `--verify-gc` 0 B en los **18** tramos (uno nuevo); interfaz probada con clics y teclas reales (Luna,
  `◀` `◀`, `▶`, fecha escrita, Relocalizada). Capturas del manual rehechas (el botón cambia de nombre) y una nueva, la 23.

- **PR #38 — Progresiones secundarias:** módulo nuevo en Personal (botón «Progres.», tecla `7`): bi-rueda con la natal dentro
  y el cielo del día progresado fuera, con el tiempo en marcha como en Tránsitos. `SecondaryProgressions`
  (`src/Core/Progressions`): un día de efemérides por año trópico (365,24219 d); MC = MC natal + arco solar en longitud;
  ASC y casas con `swe_houses_armc` (`EphemerisService.CalculateHousesFromArmc`, `TrueObliquity`) en la latitud natal. El bucle
  por frame evalúa el `StreamingSkyTimeline` de siempre en el día progresado (`MainView.SkyJd`) y `TryApplyAngles` añade AC y MC
  progresados al `ChartFrame` con trigonometría y una tabla de oblicuidad: sin Swiss Ephemeris y con 0 B. La rueda los marca en
  el borde («AC», «MC») y la tabla los lista tras Fortuna, con el día progresado en la cabecera (`ChartTable2D.OuterKind`,
  `RealJulianDayUt`). Las casas y cúspides mostradas son las natales. Para que el botón cupiera en 1680 px, los tres botones
  de Tema pasan a ser una lista desplegable. Las pruebas diferenciales destaparon tres cosas: (1) `JulianDayUtToUtc` no era la
  inversa de `UtcToJulianDayUt` la tarde del 16 de septiembre de 2033 (1 s: ahí la ΔT extrapolada de Swiss Ephemeris deja de
  seguir los segundos intercalares), corregido, y la carta progresada ya no pasa por el calendario
  (`ChartCalculator.Calculate(request, jd)`); (2) dentro de los círculos polares Swiss Ephemeris da en Regiomontano, Campano
  y Topocéntrico el medio cielo opuesto al que culmina: el arco solar se suma al meridiano real y el resultado sigue la
  convención de C; (3) el programa de referencia en C daba Plutón desplazado 0,63" en la consulta siguiente a una hecha a
  horas del cambio de fichero de 1800 (el desviado era C; el oráculo reabre ahora la biblioteca también después). Verificado:
  385/385 tests (9 nuevos); `tools/DiffFuzz` `progresiones` 36 000 casos y 0 fallos; pasada completa con la semilla 1
  (222 200 consultas): 1 diferencia, la misma que en `master` (altura de Júpiter en Espacio Local, 2,8" frente a 2"; se suma
  a las 9 de la semilla 2 anotadas en PR #37, sin corregir); `--verify-gc` 0 B en los 17 tramos; el dibujo no cambia
  respecto de `master` (Tránsitos: rueda 581 µs y tabla 1131 µs por frame, frente a 572 y 1130) y Progresiones da 660 y 1375. Capturas rehechas (la barra superior cambia)
  salvo las manuales (07, 08 y 16). Sin probar en Windows ni macOS; `tools/DiffFuzz/app.py` no se ha pasado.

- **PR #37 — Revolución solar:** módulo nuevo en Personal (botón «Rev. solar», tecla `6`). `ReturnSearch` (`src/Core/Returns`)
  busca por Newton el instante en que el Sol vuelve a su longitud natal, en el zodiaco de la carta (el retorno sideral llega
  ~20 min más tarde por año de edad), y `PersonalModule.SolarReturn` levanta la carta en el lugar natal o en otro
  (`SolarReturn`); `EphemerisService.JulianDayUtToUtc` (`swe_jdut1_to_utc`) y `ChartFrame.CopyOver` (carta fija sobre la natal:
  casas natales y aspectos cruzados). En la interfaz: año con `◀` `▶`, «Relocalizada» (la ciudad se elige en el buscador de
  Ciudad) y «Sobre natal» (bi-rueda); carta fija como Natal, con vista Estrellas y exportación. `MainView.SolarReturn.cs` es
  una parte de `MainView`. La barra superior no cabía en 1680 px con el botón nuevo: el desplegable de ayanamsa pasa de 230 a
  180 px. Verificado: 376/376 tests (12 nuevos; 30 retornos frente a `swe_solcross_ut`, < 0,001 s y ángulos < 0,001");
  `tools/DiffFuzz` con el dominio nuevo `revoluciones`, 36 000 casos y 0 fallos (la pasada completa con la semilla 2 da 9
  diferencias en casas polares y astrocartografía que ya están en `master`: anotadas en `docs/VERIFICACION.md`, sin corregir);
  `--verify-gc` 0 B por frame en los 16 tramos. Capturas rehechas con el botón nuevo salvo las manuales (07, 08 y 16); en este
  equipo `llvmpipe` falla y se tomaron con `GALLIUM_DRIVER=softpipe`. Sin probar en Windows ni macOS. La revolución lunar
  no tiene interfaz todavía (`ReturnSearch` ya la calcula y está validada).

- **PR #36 — Pruebas diferenciales, fuzzing y mutación:** `tools/DiffFuzz` compara el núcleo con Swiss Ephemeris C 2.10.03 en
  entradas aleatorias, y `app.py`, la aplicación en marcha; `SANITIZE=1` y `afl.sh` pasan la referencia por ASan, UBSan y AFL++;
  `tools/mutation.sh` ejecuta Stryker.NET. Los 296 tests anteriores pasaban y aun así había ocho fallos, todos corregidos: True
  Citra y True Revati tras pedir una estrella fija (176° en silencio), J2000 en el precálculo (449" en el Ascendente; ahora
  `J2000Ecliptic`), Placidus en latitudes altas (512"; `Placidus` itera hasta converger), horas civiles históricas redondeadas al
  minuto (`CivilZone` con la base IANA 2026f propia sustituye a `TimeZoneInfo`), constantes antiguas de ayanamsas (De Luce 22"),
  signos enteros en J2000, ayanamsas estelares al calcular solo casas e instantes imposibles sin error. Detalle, cifras y límites
  en `docs/VERIFICACION.md`. Verificado: 364/364 tests; 0 diferencias en la pasada final; 104 arranques de la aplicación (8 519
  valores) sin fallos; `--verify-gc` 0 B por frame en los 15 tramos. Sin probar en Windows ni macOS.

- **PR #35 — Auditoría de seguridad:** `SECURITY.md` (modelo de amenazas, reglas, hallazgos y procedencia de los binarios).
  Corregido: un `settings.cfg` manipulado ejecutaba código al arrancar (`ConfigFile` de Godot crea objetos con script), ahora
  `SettingsFile` en Core lee el mismo formato y solo acepta textos y enteros; cartas y ajustes se crean 0600 en macOS y Linux
  (`PrivateFiles`), y los existentes se restringen; `NatalChartStore` rechaza vistas, disparadores, filas de más de 1 MB y datos fuera de
  rango; `.gitignore` excluye los datos del usuario; `SHA256SUMS` con test. La carta natal de los tests es ficticia
  (2001-01-01 21:00, Madrid), con su referencia regenerada con `swetest` 2.10.03. Sin paquetes vulnerables ni secretos en el
  historial. Verificado: 296/296 tests; el ataque a `settings.cfg` reproducido en `master` ya no funciona; CSV de la carta natal
  idéntico a `master`; `--verify-gc` 0 B por frame en los 15 tramos. Sin probar en Windows ni macOS.

- **PR #34 — Fuentes incluidas:** la letra ya no depende del sistema. `fonts/JetBrainsMono-Regular.ttf` (sin modificar) y,
  como reserva, `PolarisDeltaSymbols.ttf`, generada por `tools/build_fonts.py` (determinista, SHA-256 de los originales
  comprobado) con los símbolos de Noto Sans igualados de tamaño y centrados, y las letras con diacríticos de GeoNames
  que faltaban (ḩ, ḑ, ṭ…). Eris pasa de «E» a su símbolo, ⯰. Las fuentes del sistema solo entran en nombres de lugar en
  otras escrituras (menos de 1000 caracteres en todo el catálogo). Licencia SIL OFL 1.1 en README y «Acerca de». Verificado: la
  misma vista con las fuentes del sistema y sin ninguna da capturas idénticas píxel a píxel; `--verify-gc` 0 B por
  frame en los 15 tramos. Capturas rehechas salvo las manuales (07, 08 y 16).

- **PR #33 — Eris:** se añade `ephe/ast136/s136199.se1` (568 KB; fichero largo de Astrodienst del 2026-11-16 a partir de
  JPL SB441/DE441, 3000 a. C.–3000 d. C.; descargado de `ephe.scryr.io`, el servidor que enlaza astro.com; SHA-256
  `17c02fa1…a7012`). El cálculo ya estaba preparado: Eris sale en rueda, tablas, precálculo y exportación en todos los
  módulos, sin aspectos. El caso sin fichero se prueba ahora con una carpeta temporal. Capturas y manual rehechos (las
  tres tomadas a mano, 07, 08 y 16, son anteriores). Verificado: 284/284 tests, el precálculo de Eris incluido;
  `--verify-gc` 0 B por frame en los 15 tramos y dibujo por frame igual que en `master` salvo la fila de más
  (tabla de Mundial 533 → 568 µs).

- **PR #32 — Licencia AGPL-3.0 y ventana «Acerca de»:** el autor añadió `LICENSE-AGPL` en `master`; este PR pone de acuerdo
  README, manual y `CLAUDE.md` §4 (Swiss Ephemeris por su opción libre; dependencias nuevas compatibles) y añade
  `ephe/LICENSE-SWISSEPH.txt`, aviso obligatorio en toda copia. SwissEphNet 2.8.0.2 declara GPL v2 o posterior, compatible
  por la GPL v3. Botón **Acerca de** en la barra superior: `About/AboutDialog` (autoría, licencia, código fuente,
  atribución a GeoNames y resto de fuentes, con enlaces) y `LicenseTexts` (textos completos de AGPL, Swiss Ephemeris,
  SwissEphNet, Apache 2.0 y los de Godot, que da el motor), incrustados en el ensamblado para que todo ejecutable los
  lleve. El selector de ayanamsa pasa a ancho fijo para que la barra quepa en 1680 px. Arreglo: en tema Claro, el texto del
  botón con foco de los diálogos era invisible (`font_focus_color`). `README.md` explica cómo generar un ejecutable;
  decisión del autor: no se distribuyen binarios, cada cual genera el suyo. `--about` para capturas; capturas rehechas.
  Verificado: 279/279 tests; `--verify-gc` 0 B por frame en los 15 tramos; ejecutable de Linux exportado con las
  plantillas oficiales, con las cuatro pestañas y el cierre con Esc probados con `xdotool`; el de Windows se genera pero
  no se ha ejecutado.
- **PR #31 — README, manual de uso y capturas:** el repositorio no tenía README ni manual. `README.md`: qué hace, instalación
  paso a paso desde Godot, primeros pasos, atajos, órdenes para desarrolladores y licencias. `docs/MANUAL.md`: todas las
  pantallas, columnas, símbolos, formularios, atajos, copias de seguridad y problemas frecuentes, con 19 capturas de la
  versión actual en `docs/img/`. `tools/capture_docs.sh` regenera 16 de ellas (perfil vacío, 2×, 256 colores) y
  `tools/annotate_overview.py` numera las zonas de la ventana; las tres de menús y formularios se toman a mano. **Al cambiar la
  interfaz, actualizar el manual y las capturas en el mismo PR.** Verificado: compilación sin avisos y, con `xdotool` sobre la aplicación, alta de una carta, búsqueda de ciudad, menú Exportar, teclado,
  rueda del ratón, campo de fecha, clic y zoom en el mapa y navegación por la tabla de eclipses.
  Cuatro arreglos hallados al escribirlo: iconos propios (`DpiTexture`, SVG) para la casilla y el cierre de los diálogos, que
  no se distinguían del fondo; barra de título de los diálogos con fondo (`InstrumentTheme.WindowFrame`); Exportar empieza en
  Documentos (`FileDialog` traía ya la carpeta de trabajo); y `PlaceCatalog.PickNear` solo calcula distancias en la banda de
  latitudes posible: con 5,2 M localidades, ~1530 → ~90 ms por clic en Debug, mismo resultado que el recorrido completo.
  279/279 tests (1 nuevo) y `--verify-gc`: 0 B por frame en los 15 tramos.
## Historial resumido

- 2026-12-10 — Commit inicial y subida del prototipo (3 escenas, 3 scripts, efemérides 1800–2400).
- 2026-12-10 — PR #1: `CLAUDE.md` y `PROGRESS.md` (reglas e inventario). PR #2: se retira OllamaSharp
  (interpretación por LLM).
- 2026-12-14 — Paso a `Godot.NET.Sdk 4.8.0` estable; se borran los `.uid` (restaurados en PR #8).
- PR #3: núcleo `src/Core` sin Godot con `EphemerisService` único y serializado, posiciones tropicales,
  siderales y topocéntricas, `swe_houses_ex` (10 sistemas), aspectos, Fortuna, dignidades, hora civil → UTC con
  DST histórico y módulos Mundial/País/Ciudad/Personal (68 tests).
- PR #4: rueda zodiacal, tablas, navegación y precálculo interpolado `src/Core/Timeline` con 0 B por frame
  (146 tests).
- PR #5: catálogo país–ciudad de GeoNames en `data/geo`, buscador `PlacePicker`, cartas natales en SQLite
  (`NatalChartStore`, hora de pared y zona) con `NatalChartDialog`, y temas Oscuro / Claro / Noche.
- PR #6/#7: búsqueda de lugares sin truncamiento y generador del catálogo completo GeoNames (`allCountries`), tema
  Noche neutro y tooltips sobre los glifos de la rueda.
- PR #8: auditoría (`.uid` restaurados, `PlaceCatalog` sin reservas de 4,2 M filas, desplegable por páginas, orbes
  reales en las cuerdas, errores del recálculo visibles) y `tools/ApiMap` → `docs/API_MAP.md` (170 tests).
- PR #9: vista **Ciclos** en Tránsitos: `src/Core/Cycles` (raíces de la fase sobre Hermite + refinado con Swiss
  Ephemeris, series por retrogradación), `CyclesPanel`, `CycleTable2D` y `CycleMap2D`; colores por aspecto (184 tests).
- PR #10: vista Ciclos en Mundial con preselecciones (Gran conjunción, Lentos, Transpersonales, Marte–Plutón) y la
  hoja de ruta reordenada (188 tests).
- PR #11: referencias fijas en Ciclos: ingresiones (cardinales o de los 12 signos) en Mundial y ASC/MC natales en
  Tránsitos (197 tests).
- PR #12: estaciones que tocan un aspecto sin cruzarlo (orbe 1°–3°), marcadas en tabla y mapa de Ciclos (204 tests).
- PR #13: vista Eclipses en Mundial (solares y lunares con tipo, magnitud, Saros y contactos; 210 tests).
- PR #14: mapa del mundo en Ciudad (Natural Earth 1:50m en `data/geo/world.tsv.gz`, `WorldMap2D`, clic para elegir
  la ciudad con `PlaceCatalog.PickNear`; 213 tests).
- PR #15: astrocartografía (líneas MC/IC/AC/DC de Sol a Plutón con `AstroCartography`/`AstroMapLines`, AR y tiempo
  sidéreo interpolados en el precálculo; 270 líneas frente a Swiss Ephemeris C, máx. 0,07"; 221 tests).
- PR #16: Espacio Local y línea central del eclipse solar en el mapa (`LocalSpace`, `EclipsePath`; 224 tests).
- PR #17: efemérides 1200–1800 (ficheros `_12`), hora local media (`LMT`) y fechas en calendario juliano (255 tests).
- PR #18: biblioteca de 44 cartas fundacionales en País (`src/Core/Mundane`, `data/mundane/foundations.tsv`; fecha
  oficial a mediodía LMT), bi-rueda de tránsitos y vista Ciclos sobre ellas (260 tests).
- PR #19: Fortuna, cazimi/combustión y estrellas fijas en rueda y tabla; se retiran los prototipos de texto; horas
  ambiguas en el formulario y esquema 2 de `CNatales.db` (264 tests).
- PR #20: exportación PNG/CSV (`CsvTable`, `CsvExport`) y espera creciente tras precálculos fallidos (267 tests).
- PR #21 y #23: catálogo completo de GeoNames (5 233 513 localidades) en fragmentos, con carga en dos fases (271 tests).
- PR #22: la pila de PRs #12–#21 llega a `master`, sin código nuevo.
- PR #25: Estrellas Reales de Persia en la carta natal y vista Estrellas con las 1 117 estrellas de `sefstars.txt`
  (`FixedStarCatalog`, `FixedStarSky`, `StarsPanel`; 307 posiciones frente a Swiss Ephemeris C; 15 tramos de `--verify-gc`).
- PR #28: rueda y tabla interactivas (cuerpo resaltado y fijado con sus aspectos), teclado y rueda del ratón para el
  tiempo, reproducción hacia atrás, `GlyphRun` y fondo de la rueda en caché (dibujo ~3 veces más barato; 278 tests).
- PR #29: zoom y desplazamiento en el mapa.
- PR #30: rótulos de astrocartografía con anti-solapamiento (MC/IC por filas, AC/DC sobre su curva) y zona `LMT` probada en Tránsitos.
