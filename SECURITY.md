# Seguridad de Polaris Delta

Qué protege el programa, de qué no protege, y las reglas que debe cumplir el código. Última auditoría: **2026-12-28**.

## Avisar de un fallo

No abras una *issue* con los detalles. Usa **Security → Report a vulnerability** en la página del repositorio en GitHub o,
si ese botón no aparece, pide al autor un canal privado sin describir el fallo. Se corrige solo la
versión de `master`.

## Superficie de ataque

Polaris Delta es un programa de escritorio de un solo usuario. No abre conexiones ni puertos, no tiene cuentas, no envía
telemetría y no se actualiza solo. Los enlaces de «Acerca de» son fijos y los abre el navegador. No ejecuta otros programas
ni usa código nativo propio; el único binario nativo añadido a Godot y .NET es SQLite.

| Entrada | ¿Fiable? | Defensa |
|---|---|---|
| `<perfil>/PolarisDelta/settings.cfg` | No: se puede copiar de otro equipo | `SettingsFile`: solo textos y enteros, máximo 64 KB; lo demás se ignora |
| `<perfil>/PolarisDelta/CNatales.db` | No: el manual explica cómo pasarla de un equipo a otro | `NatalChartStore`: consultas con parámetros, `trusted_schema=OFF`, `cell_size_check=ON`, rechazo de vistas y disparadores, 1 MB por fila como máximo, datos comprobados al leer |
| Formularios y buscadores | No | `SavedChart.Validate`; .NET rechaza las zonas horarias que son rutas |
| `ephe/`, `data/`, `fonts/` | Sí: forman parte del programa | SHA-256 en `SHA256SUMS`, comprobado por los tests; Swiss Ephemeris solo puede abrir ficheros de `ephe/` |
| Argumentos de línea de comandos | Sí: los escribe el usuario | — |

## Datos personales

Fecha, hora y lugar de nacimiento son datos personales. Se guardan **sin cifrar** y solo en el equipo.

- En macOS y Linux los ficheros se crean legibles solo por su dueño (0600; la carpeta, 0700). Los de versiones anteriores se
  restringen al usarlos. En Windows los protege la carpeta del perfil.
- Una imagen PNG o un CSV de una carta natal permite deducir la fecha y la hora de nacimiento, aunque no lleve el nombre.
- `.gitignore` excluye `CNatales.db` y `settings.cfg`: si el repositorio se clona en la carpeta del perfil, su carpeta
  coincide con la de datos.

## De qué no protege

- De otro programa que se ejecute con la misma cuenta, ni de quien tenga acceso al disco sin cifrar.
- De quien pueda escribir en la carpeta del programa: Godot carga de ahí el `.pck`, los ensamblados y `override.cfg`.
  Instálalo donde otras cuentas no puedan escribir.
- Los paquetes publicados no llevan firma de desarrollador (el de macOS, solo una firma sin identidad): Windows y macOS
  avisarán al abrirlos. Cada versión publica `SHA256SUMS.txt` para comprobar que el fichero descargado es el generado
  por la acción **Paquetes** de GitHub a partir del commit que indica su `LEEME.txt`. Descárgalos solo de la página de
  versiones del repositorio.

## Reglas para el código

1. **No leer ficheros del usuario con cargadores de Godot** (`ConfigFile`, `ResourceLoader`, `GD.Load`, `str_to_var`,
   `bytes_to_var_with_objects`, traducciones `.po`/`.translation`): pueden ejecutar scripts incrustados. Usar un lector
   propio de `src/Core` que solo acepte los tipos esperados.
2. SQL siempre con parámetros; nunca concatenar valores.
3. Todo fichero con datos del usuario se crea mediante `PrivateFiles`.
4. Un binario nuevo o cambiado se compara con su origen y se anota en `SHA256SUMS`:
   `git ls-files 'ephe/*.se1' 'data/*.gz' 'fonts/*.ttf' | LC_ALL=C sort | xargs sha256sum > SHA256SUMS`.
5. Antes de publicar una versión: `dotnet list "Polaris Delta.csproj" package --vulnerable --include-transitive` y revisar
   los avisos de Godot y [SQLite](https://www.sqlite.org/cves.html).
6. Ni secretos ni datos de nacimiento de personas reales en código, tests, capturas o commits.

## Auditoría del 2026-12-28

Alcance: las entradas, los accesos a ficheros y las llamadas al sistema del código C#, la escena y las herramientas; las
dependencias; los binarios incluidos; y los secretos en todo el historial de git. No se han revisado línea a línea los cálculos
ni el dibujo. Las pruebas se hicieron en Linux con Godot 4.8 estable; Windows y macOS se han revisado solo leyendo el código.

| # | Gravedad | Hallazgo | Estado |
|---|---|---|---|
| 1 | Alta | Un `settings.cfg` manipulado ejecutaba código al arrancar: `ConfigFile` de Godot crea objetos con scripts. Reproducido en la aplicación | Corregido: `SettingsFile` |
| 2 | Media | En Linux y macOS, cartas y ajustes se creaban legibles por las demás cuentas del equipo (0644) | Corregido: `PrivateFiles` |
| 3 | Baja | Una base de datos manipulada podía cerrar la carga con una excepción sin capturar, bloquearla con una vista sin fin o introducir coordenadas imposibles | Corregido: `NatalChartStore` |
| 4 | Baja | `CNatales.db` podía acabar en un commit si el repositorio se clonaba en el perfil | Corregido: `.gitignore` |
| 5 | Informativa | Nada detectaba un cambio en los binarios del repositorio | Corregido: `SHA256SUMS` y su test |

Comprobado y sin hallazgos:

- **Dependencias:** NuGet no informa de paquetes vulnerables. El SQLite incluido (`SQLitePCLRaw` 2.1.14) es el 3.54.0, que
  corrige todas las CVE publicadas en sqlite.org a esta fecha. SwissEphNet 2.8.0.2 es código .NET, sin partes nativas.
- **Godot:** los fallos publicados en octubre de 2026 (traducciones `.po` y `.translation`, recursos `.res`) necesitan cargar
  un fichero ajeno de esos tipos; el programa no carga ninguno.
- **Secretos:** ninguna clave, contraseña ni correo privado en ningún commit.
- **CSV:** los campos de carta y estrellas exportados no empiezan por `=`, `+` o `@`, y ninguno contiene texto escrito por el
  usuario, así que una hoja de cálculo no los toma por fórmulas.

Procedencia de los binarios:

| Fichero | Comparado con | Resultado |
|---|---|---|
| `sepl_12`, `semo_12`, `seas_12` | Repositorio oficial de Swiss Ephemeris (`aloistr/swisseph`) | Idénticos |
| `sepl_18`, `semo_18` | Paquete npm `swisseph` 0.5.17 (edición DE431) | Idénticos |
| `ast136/s136199.se1` (Eris) | `ephe.scryr.io`, descargado de nuevo | Idéntico; Astrodienst no publica una suma con la que contrastarlo |
| `seas_18` | Edición oficial actual (DE441) | Edición anterior (2023, DE431), sin copia idéntica localizada. Quirón difiere ≤ 0,6" y Ceres, Palas, Juno y Vesta ≤ 6,1" en 1801–2399 |
| `JetBrainsMono-Regular.ttf` | Publicación oficial 2.304 | Idéntico |

Riesgo aceptado: no hay `packages.lock.json`. Las versiones están fijadas y nuget.org no permite sustituir una publicada; el
fichero de bloqueo cambiaría en cada exportación, porque Godot restaura para el sistema de destino.
