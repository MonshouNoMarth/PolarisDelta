# Polaris Delta

Programa de escritorio de **astrología técnica**: calcula y dibuja posiciones planetarias, casas, aspectos, tránsitos,
ciclos, eclipses y estrellas fijas con [Swiss Ephemeris](https://www.astro.com/swisseph/). Se limita a la parte
matemática y geométrica: muestra datos con precisión de segundos de arco y no redacta interpretaciones.

![Tránsitos sobre una carta natal](docs/img/05-transitos.png)

**[Manual de uso](docs/MANUAL.md)** · [Descargar](#descargar-el-programa) · [Primeros pasos](#primeros-pasos) ·
[Atajos](#atajos-más-útiles) · [Para desarrolladores](#para-desarrolladores) · [Licencia](#licencia)

## Qué puedes hacer

| Módulo | Para qué sirve |
|---|---|
| **Mundial** | Cielo del momento para toda la Tierra, ciclos entre planetas, ingresiones y eclipses |
| **País** | Cielo en la capital de un país, o tránsitos sobre una de las 44 cartas fundacionales incluidas |
| **Ciudad** | Cielo visto desde cualquier localidad y mapa con astrocartografía, Espacio Local y eclipses |
| **Natal** | Cartas natales guardadas en tu ordenador |
| **Tránsitos** | El cielo en movimiento sobre una carta natal, con las fechas exactas de cada aspecto |
| **Revoluciones** | La carta del instante en que el Sol vuelve a su posición natal cada año (revolución solar) o la Luna cada 27,3 días (revolución lunar), en el lugar de nacimiento o en otra ciudad |
| **Progresiones** | Progresiones secundarias sobre la natal (un día por año), con ascendente y medio cielo por arco solar |

En todos ellos puedes cambiar entre zodiaco **tropical** y **sideral** (19 ayanamsas), mover el tiempo entre los años
1201 y 2399, consultar 1 117 estrellas y objetos fijos, y guardar lo que ves como imagen PNG o tabla CSV. Hay 10
sistemas de casas (en Mundial no se usan) y tres temas de color.

| | |
|---|---|
| ![Mapa con un eclipse](docs/img/13-mapa-eclipse.png) | ![Vista Ciclos](docs/img/10-ciclos-transitos.png) |
| Mapa de Ciudad: eclipse del 12-08-2026 | Ciclos: fechas exactas de los tránsitos |

## Instalación

### Descargar el programa

En la página de [versiones](https://github.com/MonshouNoMarth/PolarisDelta/releases) hay un paquete para cada sistema.
No hay instalador: se descomprime y se abre. Cada paquete trae todo lo necesario (no hace falta instalar Godot ni .NET)
y ocupa unos 200 MB.

| Sistema | Fichero | Cómo abrirlo |
|---|---|---|
| **Windows** 10 u 11 (64 bits) | `PolarisDelta-…-windows-x86_64.zip` | Botón derecho → **Extraer todo** y abre `Polaris Delta.exe`. El primer día Windows avisará de que no reconoce el programa: pulsa **Más información → Ejecutar de todas formas** |
| **macOS** 11 o posterior (Intel y Apple Silicon) | `PolarisDelta-…-macos-universal.zip` | Descomprime y arrastra **Polaris Delta** a Aplicaciones. La primera vez macOS no lo abrirá con doble clic: ciérralo, ve a **Ajustes del Sistema → Privacidad y seguridad** y pulsa **Abrir igualmente** (antes de macOS 15: botón derecho → **Abrir**) |
| **Linux** (x86-64) | `PolarisDelta-…-linux-x86_64.tar.gz` | `tar xzf` y ejecuta `Polaris Delta.x86_64` |

Los avisos de Windows y macOS salen porque los paquetes no llevan firma de pago; puedes comprobar que el fichero es el
publicado con `SHA256SUMS.txt`, que acompaña a cada versión. Mantén juntos el ejecutable y las carpetas que lo
acompañan. El paquete de Linux está probado; los de Windows y macOS se prueban de forma automática al generarlos (se
abren y dibujan una carta), pero aún no a mano en equipos reales: si algo falla, abre una
[incidencia](https://github.com/MonshouNoMarth/PolarisDelta/issues).

El programa funciona sin conexión a internet y tus cartas no salen de tu ordenador ([seguridad](SECURITY.md)). Conviene
tener unos 2 GB de memoria libre: el catálogo completo de localidades ocupa cerca de 1 GB una vez cargado.

Si algo falla, mira [Problemas frecuentes](docs/MANUAL.md#problemas-frecuentes) en el manual.

### Abrirlo desde el código

Para modificar el programa o usar la versión en desarrollo:

1. **Instala el SDK de .NET 10** desde <https://dotnet.microsoft.com/download/dotnet/10.0> (descarga «SDK», no «Runtime»).
2. **Descarga Godot 4.8 en la versión «.NET»** desde <https://godotengine.org/download>. La versión normal, sin .NET,
   no sirve. No necesita instalación: descomprímelo en una carpeta.
3. **Descarga este proyecto:** en la página de GitHub, botón verde **Code → Download ZIP**, y descomprímelo. Si usas
   Git: `git clone https://github.com/MonshouNoMarth/PolarisDelta.git`. Ocupa algo más de 100 MB.
4. **Abre Godot**, pulsa **Importar** y elige el fichero `project.godot` de la carpeta del proyecto.
5. Con el proyecto abierto, pulsa **F5** (o el botón ▶ de arriba a la derecha). La primera vez tarda más porque
   compila el programa.

Las siguientes veces basta con abrir Godot, elegir **Polaris Delta** en la lista y pulsar **F5**.

### Generar los paquetes

`tools/package.sh` genera en `dist/` los mismos paquetes que se publican (Linux, Windows y macOS), desde Linux o macOS:

```bash
GODOT=/ruta/godot RCODESIGN=/ruta/rcodesign tools/package.sh [linux] [windows] [macos]
```

Necesita las plantillas de exportación de Godot 4.8 .NET (**Editor → Administrar plantillas de exportación**) y, para
macOS, [rcodesign](https://github.com/indygreg/apple-platform-rs/releases). Las opciones de exportación están en
`export_presets.cfg`; `ephe/` y `data/` no van dentro del `.pck`, sino como carpetas junto al ejecutable (en macOS, en
`Contents/Resources`), porque Swiss Ephemeris necesita ficheros reales. En GitHub, la acción **Paquetes** hace lo mismo
al crear una etiqueta `v…` y deja los paquetes en un borrador de versión.

Si das el programa a otras personas, la AGPL te obliga a ofrecerles también el código fuente exacto con el que lo
generaste: cada paquete lleva un `LEEME.txt` con la dirección del código y su commit, y las licencias van dentro del
programa, en **Acerca de**, y en la carpeta `licencias`.

## Primeros pasos

1. Al abrirse verás **Mundial**: el cielo de este momento.
2. Pulsa **Natal** y luego **Nueva**. Escribe nombre, fecha y hora de nacimiento, busca la ciudad y pulsa **Guardar**.
3. Pulsa **Tránsitos**: tu carta queda dentro de la rueda y los planetas de hoy fuera.
4. Pasa el ratón por un planeta para resaltar sus aspectos. Haz **clic** para dejarlo fijado y **Esc** para soltarlo.
5. Pulsa **Espacio** para poner el tiempo en marcha, y otra vez para pararlo.
6. Pulsa **Ciclos → Buscar** para obtener las fechas exactas de los próximos tránsitos.

El [manual de uso](docs/MANUAL.md) explica cada pantalla, con capturas y el significado de todas las columnas y símbolos.

## Atajos más útiles

| Tecla o ratón | Acción |
|---|---|
| `1` a `7` | Mundial, País, Ciudad, Natal, Tránsitos, Revoluciones, Progresiones |
| `Espacio` / `R` | Reproducir o pausar / invertir el sentido |
| `←` `→` | Una hora atrás o adelante (con `Mayús`, un día; con `Ctrl`, un minuto) |
| `Re Pág` `Av Pág` | 30 días atrás o adelante |
| `Inicio` | Volver al momento actual |
| `T` | Cambiar entre tropical y sideral |
| Rueda del ratón sobre la carta | Una hora atrás o adelante |

La lista completa está en el [manual](docs/MANUAL.md#atajos-de-teclado-y-ratón).

## Para desarrolladores

Godot 4.8 + C# (.NET 10). `src/Core` es C# puro, sin Godot; `src/Presentation` contiene la interfaz.

```bash
dotnet build "Polaris Delta.csproj"                 # compilar
godot --headless --path . --import                  # importar recursos la primera vez
godot --path .                                      # ejecutar
dotnet test tests/PolarisDelta.Core.Tests           # tests del núcleo
tools/DiffFuzz/run.sh                               # comparar con Swiss Ephemeris C en entradas aleatorias
GODOT=/ruta/godot tools/package.sh linux            # generar el paquete descargable
godot --headless --path . -- --verify-gc            # comprobar 0 B de asignaciones por frame
GODOT=/ruta/godot tools/capture_docs.sh             # regenerar las capturas de docs/img
```

| Documento | Contenido |
|---|---|
| [docs/MANUAL.md](docs/MANUAL.md) | Manual de uso |
| [CLAUDE.md](CLAUDE.md) | Reglas de arquitectura, precisión y rendimiento |
| [PROGRESS.md](PROGRESS.md) | Estado, verificación, limitaciones conocidas e historial |
| [docs/VERIFICACION.md](docs/VERIFICACION.md) | Qué se ha comprobado en ejecución, con qué precisión y qué no |
| [docs/API_MAP.md](docs/API_MAP.md) | Tipos y firmas de cada script (generado) |
| [SECURITY.md](SECURITY.md) | Seguridad y datos personales: qué protege el programa, reglas, auditoría y cómo avisar de un fallo |
| [data/geo/LEEME.md](data/geo/LEEME.md) | Origen y regeneración de los datos geográficos |
| [CONTRIBUTING.md](CONTRIBUTING.md) | Cómo avisar de un error o proponer un cambio |

## Licencia

Copyright © 2026 MonshouNoMarth.

Polaris Delta es software libre bajo la **GNU Affero General Public License, versión 3** (AGPL-3.0); el texto completo
está en [LICENSE-AGPL](LICENSE-AGPL) y en el botón **Acerca de** del programa. Puedes usarlo, estudiarlo, modificarlo y redistribuirlo. Si distribuyes el
programa o una versión modificada, o das acceso por red a una versión modificada, debes ofrecer también su código
fuente bajo la misma licencia. Se entrega **sin ninguna garantía**.

### Componentes y datos de terceros

- **Swiss Ephemeris** (Astrodienst): tiene licencia doble y este proyecto usa la opción libre, no la profesional. Los
  ficheros de `ephe/` (incluido el de Eris, `ast136/s136199.se1`) van bajo AGPL; su aviso, que debe acompañar a toda copia, está en
  [ephe/LICENSE-SWISSEPH.txt](ephe/LICENSE-SWISSEPH.txt).
- **SwissEphNet** 2.8 (Yan Grenier): adaptación a .NET de Swiss Ephemeris, bajo GPL versión 2 o posterior
  ([aviso](licenses/SwissEphNet.txt)), compatible con la AGPL-3.0 a través de la GPL versión 3.
- **Godot Engine** y **Microsoft.Data.Sqlite**: MIT. **SQLitePCLRaw**: [Apache 2.0](licenses/Apache-2.0.txt). **SQLite**: dominio público.
- **JetBrains Mono** y un subconjunto de **Noto Sans Symbols**, **Noto Sans Symbols 2** y **Noto Sans Mono** (carpeta
  `fonts/`): [SIL Open Font License 1.1](licenses/OFL-1.1.txt).
- **GeoNames** (<https://www.geonames.org>): localidades, licencia Creative Commons Attribution 4.0.
- **Natural Earth** (<https://www.naturalearthdata.com>): costas y fronteras, dominio público.
- **Base de datos de zonas horarias IANA** (<https://www.iana.org/time-zones>): dominio público.
- **Unicode CLDR**: nombres de países en español, [Unicode License v3](licenses/Unicode-3.0.txt).
- Las **cartas fundacionales** (`data/mundane/foundations.tsv`) son una recopilación propia de fechas oficiales y van
  bajo la licencia del proyecto.

Las herramientas que generan los datos (geonamescache y Babel, MIT y BSD) y las que verifican los cálculos (pyswisseph
y la biblioteca en C de Swiss Ephemeris, AGPL) no se distribuyen con el programa.
