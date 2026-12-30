# CLAUDE.md — PolarisDelta

Reglas obligatorias para cualquier sesión de Claude (o colaborador) que trabaje en este repositorio.
Léelas junto con `PROGRESS.md` **antes** de planificar o escribir código.

## 1. Producto

Suite de **Astrología Técnica** (enfoque estrictamente matemático y geométrico: astronomía posicional,
sin lenguaje místico ni *new age*) construida en **Godot 4.8 + C# (.NET 10)** sobre **Swiss Ephemeris**.

Módulos:

1. **Mundana — Mundial:** ciclos planetarios globales, ingresiones cardinales, eclipses, conjunciones mayores.
2. **Mundana — País:** cartas nacionales/fundacionales, ciclos político-económicos, coordenadas nacionales.
3. **Mundana — Ciudad:** relocalización, ángulos topocéntricos, líneas de horizonte/meridiano
   (Astrocartografía / Espacio Local), tránsitos urbanos.
4. **Personal:** carta natal de alta precisión, sistemas de casas (`swe_houses_ex`), tránsitos en tiempo real
   y *scrubbing* temporal, revoluciones solar y lunar (en el lugar natal o relocalizadas) y progresiones secundarias
   (un día por año trópico; ASC y MC por arco solar en longitud).

Sistemas de referencia conmutables en tiempo real: **Tropical** y **Sideral** (Ayanamsa configurable vía
`swe_set_sid_mode` + `SEFLG_SIDEREAL`).

## 2. Protocolo de trabajo

1. **Leer antes de escribir:** no propongas firmas, arquitecturas ni código sin haber leído los `.cs`, `.tscn`
   y `.csproj` implicados. Si falta un archivo clave, detente y pídelo.
   - **Mapa de API:** `docs/API_MAP.md` lista cada script con sus tipos, miembros no privados y la firma de todos
     sus métodos (con número de línea). Consúltalo (o búscalo con `grep`) para ubicar firmas y dependencias y abre
     solo los `.cs` cuyos cuerpos vayas a leer o cambiar. Es generado: tras cambiar firmas, regenéralo con
     `dotnet run --project tools/ApiMap` en el mismo PR.
2. **Verificación:** todo cambio de cálculo astronómico se valida contra Swiss Ephemeris con precisión de
   segundos de arco (test o tabla de referencia en el PR). Todo cambio en bucles de actualización o `_Draw`
   se valida con **0 B de asignaciones GC** por frame.
   - Referencias: `tests/tools/generate_*_reference.py` (pyswisseph, Swiss Ephemeris C) generan las tablas de los
     tests; usar `swe.utc_to_jd` como la aplicación y un proceso por bloque de efemérides (1200 y 1800).
   - Pruebas diferenciales: `tools/DiffFuzz/run.sh [semilla] [escala] [dominios]` compara el núcleo con Swiss Ephemeris C en
     entradas aleatorias, y `tools/DiffFuzz/app.py`, la aplicación en marcha. Pásalas al tocar un cálculo; un fallo nuevo se fija
     en `FuzzingRegressionTests` y se anota en `docs/VERIFICACION.md`.
   - GC: `godot --headless --path . -- --verify-gc` (18 tramos; todos deben dar 0 B). No carga el catálogo de lugares.
     Informa además de los µs de `_Draw` de rueda y tabla por frame y de los ms que cada acción simulada ocupa el
     hilo principal: compáralos con los de `master` al tocar el dibujo o el cambio de módulo.
   - Texto en `_Draw`: `GlyphRun` (carácter a carácter), no `DrawString` por rótulo: su caché de texto maquetado es
     pequeña y con muchos rótulos distintos cada uno se remaqueta en cada frame.
   - Comprobación visual: `--screenshot=ruta --module=world|country|city|natal|transits|solarreturn|progressions [--return-lunar] [--stars] [--select=Mars]` (con `xvfb-run` y
     `--rendering-driver opengl3`); tras crear scripts de `Presentation`, `godot --headless --path . --import`
     genera sus `.uid`.
3. **Ramas y PRs:** nunca se trabaja directamente sobre `master`. Una rama y un PR por bloque funcional.
   Si los PRs se apilan (base = rama del PR anterior), al fusionarlos hay que llevar la cima de la pila a `master`
   (como en PR #22): fusionar un PR apilado solo lo integra en su rama base.
4. **Cierre de tarea:** al terminar cada PR, actualiza `PROGRESS.md`: deja detallados solo los últimos
   5–10 PRs y compacta el historial anterior en un resumen cronológico breve.
   Si el PR cambia la interfaz, actualiza también `docs/MANUAL.md` (y `README.md` si procede) y sus capturas con
   `GODOT=/ruta/godot tools/capture_docs.sh [nombre…]`.
5. **Idioma:** documentación y mensajes de commit en español; identificadores de código en inglés
   (los scripts heredados en español se migrarán al refactorizar).

## 3. Arquitectura y estructura de carpetas

```
src/
  Core/                 C# puro. PROHIBIDO `using Godot;`
    Ephemeris/          Único punto de contacto con Swiss Ephemeris
    Astro/              Modelos (readonly struct), aspectos, casas, dignidades, tiempo (JD/ΔT, LMT, juliano)
    Modules/            Mundial / País / Ciudad / Personal (lógica, sin UI)
    Timeline/           Precálculo interpolado del cielo (bucle por frame sin Swiss Ephemeris)
    Cycles/ Eclipses/   Búsqueda de aspectos exactos, estaciones y eclipses
    Returns/            Retorno del Sol o la Luna a una longitud (revoluciones)
    Progressions/       Progresiones secundarias (día progresado y ángulos por arco solar)
    AstroMap/           Astrocartografía, Espacio Local y trayectoria de eclipses
    Mundane/            Biblioteca de cartas fundacionales
    Stars/              Catálogo de estrellas fijas (sefstars.txt), Estrellas Reales y posiciones de todo el catálogo
    Geo/ Storage/       Catálogo de lugares (GeoNames) y cartas natales (SQLite)
    Export/ Layout/     CSV y anti-solapamiento de glifos
  Presentation/         Nodos Godot: ZodiacWheel2D, tablas, mapa, Ciclos, Eclipses, Estrellas, Acerca de, controles, tema
scenes/                 Main.tscn (escena única)
ephe/                   Ficheros .se1 / sefstars.txt (datos, no código)
data/                   geo/ (catálogo de lugares, contorno del mundo; LEEME.md con fuentes y licencias),
                        mundane/ (foundations.tsv), tz/ (zonas IANA, generado con tools/build_zones.py)
fonts/                  JetBrains Mono y PolarisDeltaSymbols (símbolos; generada con tools/build_fonts.py)
licenses/               Licencias de bibliotecas incrustadas en el ensamblado (las muestra «Acerca de»)
tests/                  Tests de Core (xUnit), sin dependencia de Godot; tests/tools/ genera las referencias
docs/                   MANUAL.md (manual de uso), VERIFICACION.md (lo comprobado en ejecución), img/ (capturas), API_MAP.md (generado)
tools/                  ApiMap (docs/API_MAP.md), DiffFuzz (pruebas diferenciales), build_zones.py, build_places.py, build_world_outline.py, build_fonts.py, capture_docs.sh, package.sh (paquetes descargables)
```

- `src/Core` no depende de Godot y debe poder compilarse y testearse con `dotnet test` sin el motor.
- `src/Presentation` consume `Core` mediante interfaces/structs; nunca llama a Swiss Ephemeris directamente.
- Nombres: `PascalCase` para tipos y miembros públicos, `_camelCase` para campos privados, un tipo por archivo.

## 4. Swiss Ephemeris

- Toda llamada a Swiss Ephemeris vive en `src/Core/Ephemeris/`. Una **única instancia** compartida,
  inicializada una vez (`swe_set_ephe_path`) y liberada al salir (`swe_close`).
- *Thread-safety:* Swiss Ephemeris guarda estado global (modo sideral, topocéntrico, caché de ficheros).
  Todo acceso pasa por el wrapper, que serializa las llamadas (lock) o usa una instancia por hilo.
- Cambiar `swe_set_sid_mode` / `swe_set_topo` es estado global: el wrapper lo encapsula y lo restaura.
- Comprobar **siempre** el código de retorno y `serr`; un error nunca se convierte silenciosamente en 0°.
- Ficheros de efemérides requeridos en `ephe/`: `sepl_*.se1`, `semo_*.se1`, `seas_*.se1` (bloques `_12` y `_18`:
  1200–2400), `sefstars.txt`, `seasnam.txt`, `swe_deltat.txt` y los asteroides numerados usados
  (`ast136/s136199.se1`, Eris, versión larga: 3000 a. C.–3000 d. C.).
- Licencia: el proyecto es **AGPL-3.0** (`LICENSE-AGPL`) y usa Swiss Ephemeris por su opción libre, no la profesional.
  Conservar `ephe/LICENSE-SWISSEPH.txt` en toda copia. Toda dependencia o dato nuevo debe ser compatible con la AGPL-3.0
  y figurar en el apartado «Licencia» de `README.md` y en `AboutDialog` / `LicenseTexts` (`src/Presentation/About`).

## 5. Precisión numérica

- Toda la capa astronómica (JD, longitudes, latitudes, declinaciones, velocidades, trigonometría esférica)
  en `double`. Conversión a `float` **solo** en el paso final de dibujo en Godot.
- Tiempo: entrada civil → UTC (con zona horaria y DST reales de `CivilZone`, nunca `TimeZoneInfo` ni un offset fijo) → `swe_utc_to_jd` /
  `swe_julday`. Nunca usar `DateTime.Now` como UT.
- Formato de posiciones: `° ' "` (grados, minutos y segundos de arco), redondeo explícito y coherente.

## 6. Política Zero-GC

Dentro de `_Process`, `_PhysicsProcess`, `_Draw`, manejadores de *scrubbing* temporal y cualquier bucle por frame:

- Prohibido: `new` de clases, LINQ, `string` interpolado/concatenado, *boxing*, closures/lambdas que capturen,
  `foreach` sobre interfaces, `List<T>` que crezca, `Dictionary` con claves `string` en caliente.
- Usar: `readonly struct`, `Span<T>`, `stackalloc`, arrays y *pools* preasignados, buffers `char[]`
  reutilizados para texto, celdas de tabla recicladas.
- Las asignaciones solo se permiten en inicialización (`_Ready`) o en acciones puntuales del usuario fuera del
  bucle por frame.

## 7. UI — estética de instrumento científico

- Paleta oscura neutra de alto contraste; controles planos (`StyleBoxFlat`), botones segmentados.
- Tipografía monoespaciada con cifras tabulares para que los números no vibren durante tránsitos: JetBrains Mono,
  incluida en `fonts/`. Un símbolo nuevo que no esté en ella se añade a `tools/build_fonts.py`; no depender del sistema.
- `ZodiacWheel2D`: dibujo vectorial en `_Draw()` nítido en HiDPI/4K; anillos graduados, casas, ejes cardinales,
  bi-rueda para tránsitos, anti-solapamiento de glifos, cuerdas de aspectos con grosor proporcional al orbe.
- Tablas de alta densidad con celdas reutilizadas: Posiciones (Signo, `° ' "`, Casa, Longitud 360°, Latitud,
  Declinación, Velocidad, D/Rx), Cúspides I–XII, Aspectos (orbe exacto, Aplicativo/Separativo).

## 8. Seguridad

Reglas completas y auditoría en `SECURITY.md`. Obligatorio:

- Ningún fichero del usuario se lee con cargadores de Godot (`ConfigFile`, `ResourceLoader`, `str_to_var`…): ejecutan los
  scripts que lleven incrustados. Los ajustes van por `SettingsFile` (Core).
- Los ficheros con datos del usuario se crean con `PrivateFiles`; SQL siempre con parámetros.
- Un binario nuevo o regenerado (`ephe/`, `data/`, `fonts/`) se compara con su origen y se anota en `SHA256SUMS` (hay un test).
- Ni secretos ni datos de nacimiento de personas reales en código, tests, capturas o commits.

## 9. Build

- Godot **4.8** con soporte .NET; `TargetFramework` `net10.0`.
- Versiones de paquetes NuGet **fijadas** (nunca `*`).
- Paquetes descargables: `GODOT=/ruta/godot RCODESIGN=/ruta/rcodesign tools/package.sh [linux] [windows] [macos]` (opciones en
  `export_presets.cfg`; `ephe/` y `data/` van como carpetas reales, las localiza `AppFiles`). La versión es `config/version` de
  `project.godot`. La acción **Paquetes** (`.github/workflows/package.yml`) los genera con una etiqueta `v…`, los abre en
  Windows y macOS y los deja en un borrador de versión; publicar la versión es decisión del autor.
