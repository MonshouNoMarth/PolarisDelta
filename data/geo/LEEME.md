# Catálogo de lugares (país–ciudad)

| Fichero | Contenido |
|---|---|
| `cities.tsv.gz` | 490 654 localidades pobladas de GeoNames (clase geográfica P) con población conocida (≥ 1 habitante) y todas las capitales nacionales (PPLC): coordenadas, población y zona horaria IANA. 12 MB; se carga primero (~1 s, ~93 MB). |
| `cities-extra-1..3.tsv.gz` | Las 4 742 859 localidades restantes (población 0, sin registrar), en fragmentos de 1,6 millones de filas (< 30 MB cada uno). Con ellos el catálogo completo tiene 5 233 513 localidades: ~10 s más de carga en segundo plano y ~950 MB de memoria. Si se eliminan, la aplicación usa solo `cities.tsv.gz`. |
| `countries.tsv` | Países con nombre en español y su capital (la PPLC de GeoNames; si no hay, por nombre o la más poblada). |
| `world.tsv.gz` | Contorno del mundo para el mapa del módulo Ciudad: 1821 polilíneas (costas y fronteras terrestres) con lon/lat en grados a 2 decimales (~1 km). |

## Fuentes y licencias

- **GeoNames** — <https://www.geonames.org>, licencia **Creative Commons Attribution 4.0**. Se deriva de `allCountries.zip`, conservando entidades de clase P con zona horaria.
- **Nombres de países en español** — Unicode CLDR, a través de Babel.
- **Natural Earth** — <https://www.naturalearthdata.com>, **dominio público**. `world.tsv.gz` se deriva de `ne_50m_coastline` y `ne_50m_admin_0_boundary_lines_land` (escala 1:50m). No exige atribución, pero se cita como fuente.

La atribución a GeoNames debe acompañar a cualquier distribución de la aplicación (pantalla «Acerca de» o documentación).

## Regenerar el catálogo completo

Descargar `allCountries.zip` desde <https://download.geonames.org/export/dump/allCountries.zip>, obtener `countries.json` de geonamescache y Babel, y ejecutar:

```
python3 tools/build_places.py [--min-population=0] /ruta/allCountries.zip /ruta/geonamescache/data/countries.json /ruta/babel data/geo
```

Versión versionada: volcado del 2026-12-20, geonamescache 2.0.0 y Babel 2.16.0, `--min-population=0` (por defecto):
los 5,2 millones de núcleos, incluidas aldeas sin población registrada. Con `--min-population=1` solo sale `cities.tsv.gz`
(y se borran los fragmentos anteriores).

El generador filtra la clase P (localidades pobladas). Usa SQLite temporal para ordenar millones de registros sin mantener el conjunto completo en memoria. La salida gzip es determinista.

## Regenerar el contorno del mundo

Descargar `ne_50m_coastline.geojson` y `ne_50m_admin_0_boundary_lines_land.geojson` de <https://github.com/nvkelso/natural-earth-vector> (`geojson/`) y ejecutar:

```
python3 tools/build_world_outline.py ne_50m_coastline.geojson ne_50m_admin_0_boundary_lines_land.geojson data/geo
```

La salida gzip es determinista.

## Exportación

`cities.tsv.gz`, `cities-extra-*.tsv.gz`, `countries.tsv` y `world.tsv.gz` no son recursos de Godot: al exportar, añadir `data/geo/*` en *Resources → Filters to export non-resource files*, o copiar `data/geo/` junto al ejecutable.
