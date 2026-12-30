#!/usr/bin/env python3
"""Genera el catálogo offline de todas las localidades pobladas de GeoNames.

Fuente: allCountries.zip (GeoNames, CC BY 4.0), filtrado por feature class P
(ciudades, pueblos y demás núcleos habitados) y con zona horaria IANA.
El orden final es población descendente para priorizar localidades mayores.

Salida: cities.tsv.gz con las localidades de población conocida (≥ 1) y las capitales nacionales (PPLC), y
cities-extra-N.tsv.gz con el resto (población 0, sin registrar) en fragmentos de 1,6 millones de filas.
Con --min-population=N (por defecto 0, catálogo completo de 5,2 millones) solo se conservan las localidades con
al menos N habitantes y, siempre, las capitales; con N ≥ 1 no hay fragmentos extra.
La capital de cada país es la PPLC de GeoNames; si no hay, la localidad con el nombre de la capital de
geonamescache (sin distinguir acentos) y, si tampoco, la más poblada.
"""
import gzip
import io
import json
import os
import sqlite3
import sys
import tempfile
import unicodedata
import zipfile

ALT_MIN_POPULATION = 100_000
EXTRA_ROWS_PER_FILE = 1_600_000

def write_rows(path: str, rows) -> None:
    with gzip.GzipFile(path, "wb", compresslevel=9, mtime=0) as compressed:
        with io.TextIOWrapper(compressed, encoding="utf-8", newline="") as output:
            for row in rows:
                output.write("\t".join((str(row[0]), row[1], row[2], f"{row[3]:.5f}", f"{row[4]:.5f}", str(row[5]), row[6], row[7])) + "\n")

def latin(s: str) -> bool:
    return all(not ch.isalpha() or unicodedata.name(ch, "").startswith("LATIN") for ch in s)

def clean(s: str) -> str:
    return s.replace("\t", " ").replace("|", " ").replace("\n", " ").strip()

def fold(s: str) -> str:
    return "".join(ch for ch in unicodedata.normalize("NFKD", s.casefold()) if not unicodedata.combining(ch))

def main(all_countries_zip: str, countries_json: str, babel_dir: str, out_dir: str, min_population: int = 0) -> None:
    sys.path.insert(0, babel_dir)
    from babel import Locale
    es = Locale("es").territories
    countries = json.load(open(countries_json, encoding="utf-8"))
    os.makedirs(out_dir, exist_ok=True)

    # SQLite ordena millones de filas en disco, sin retener diccionarios en RAM.
    with tempfile.TemporaryDirectory(prefix="polaris-places-") as tmp:
        db = sqlite3.connect(os.path.join(tmp, "places.sqlite"))
        db.execute("PRAGMA journal_mode=OFF")
        db.execute("PRAGMA synchronous=OFF")
        db.create_function("fold", 1, fold, deterministic=True)
        db.execute("CREATE TABLE places (id INTEGER, name TEXT, country TEXT, lat REAL, lon REAL, population INTEGER, tz TEXT, alt TEXT, fcode TEXT)")
        batch = []
        with zipfile.ZipFile(all_countries_zip) as archive:
            member = next((n for n in archive.namelist() if n.endswith("allCountries.txt")), None)
            if member is None:
                raise RuntimeError("allCountries.zip no contiene allCountries.txt")
            with archive.open(member) as raw:
                for raw_line in io.TextIOWrapper(raw, encoding="utf-8"):
                    f = raw_line.rstrip("\n").split("\t")
                    if len(f) < 19 or f[6] != "P" or not f[17] or not f[8]:
                        continue
                    try:
                        geoname_id = int(f[0])
                        latitude, longitude = float(f[4]), float(f[5])
                        population = int(f[14] or 0)
                    except ValueError:
                        continue
                    if population < min_population and f[7] != "PPLC":
                        continue
                    name = clean(f[1])
                    if not name:
                        continue
                    alt = ""
                    if population >= ALT_MIN_POPULATION:
                        seen, picked = {name.casefold()}, []
                        for candidate in f[3].split(","):
                            candidate = clean(candidate)
                            if (not candidate or len(candidate) > 40 or
                                (len(candidate) <= 4 and candidate.isupper()) or
                                not latin(candidate) or candidate.casefold() in seen or
                                any(ch.isdigit() for ch in candidate)):
                                continue
                            seen.add(candidate.casefold())
                            picked.append(candidate)
                        alt = "|".join(picked)
                    batch.append((geoname_id, name, f[8], latitude, longitude, population, f[17], alt, f[7]))
                    if len(batch) >= 20_000:
                        db.executemany("INSERT INTO places VALUES (?,?,?,?,?,?,?,?,?)", batch)
                        batch.clear()
        if batch:
            db.executemany("INSERT INTO places VALUES (?,?,?,?,?,?,?,?,?)", batch)
        db.commit()
        db.execute("CREATE INDEX places_order ON places(population DESC, name)")
        db.execute("CREATE INDEX places_country_capital ON places(country, fold(name), population DESC)")
        db.execute("CREATE INDEX places_country_population ON places(country, population DESC)")

        count = db.execute("SELECT COUNT(*) FROM places").fetchone()[0]
        # Fichero principal: población conocida y capitales (se carga primero). El resto (población 0) va en
        # fragmentos de EXTRA_ROWS_PER_FILE filas, por debajo del aviso de 50 MB por fichero de GitHub. Como todos
        # tienen población 0, principal + fragmentos sigue en orden de población descendente y los índices del
        # principal no cambian al añadir los fragmentos.
        for stale in os.listdir(out_dir):
            if stale.startswith("cities-extra-") and stale.endswith(".tsv.gz"):
                os.remove(os.path.join(out_dir, stale))
        main_rows = db.execute("SELECT id,name,country,lat,lon,population,tz,alt FROM places "
                               "WHERE population>0 OR fcode='PPLC' ORDER BY population DESC,name,id")
        write_rows(os.path.join(out_dir, "cities.tsv.gz"), main_rows)
        extra_rows = db.execute("SELECT id,name,country,lat,lon,population,tz,alt FROM places "
                                "WHERE population<=0 AND fcode<>'PPLC' ORDER BY population DESC,name,id")
        shard = 0
        while True:
            chunk = extra_rows.fetchmany(EXTRA_ROWS_PER_FILE)
            if not chunk:
                break
            shard += 1
            write_rows(os.path.join(out_dir, f"cities-extra-{shard}.tsv.gz"), chunk)

        by_country = {}
        for iso, info in sorted(countries.items()):
            capital = fold(info.get("capital") or "")
            row = db.execute("SELECT id FROM places WHERE country=? AND fcode='PPLC' ORDER BY population DESC, id LIMIT 1", (iso,)).fetchone()
            if row is None and capital:
                row = db.execute("SELECT id FROM places WHERE country=? AND fold(name)=? ORDER BY population DESC, id LIMIT 1", (iso, capital)).fetchone()
            if row is None:
                row = db.execute("SELECT id FROM places WHERE country=? ORDER BY population DESC, id LIMIT 1", (iso,)).fetchone()
            if row is not None:
                by_country[iso] = (es.get(iso, info["name"]), int(row[0]))
        with open(os.path.join(out_dir, "countries.tsv"), "w", encoding="utf-8", newline="\n") as output:
            for iso, (name, capital_id) in sorted(by_country.items()):
                output.write(f"{iso}\t{clean(name)}\t{capital_id}\n")
        db.close()
    print(f"{count} localidades pobladas ({shard} fragmentos extra), {len(by_country)} países")

if __name__ == "__main__":
    args = [a for a in sys.argv[1:] if not a.startswith("--min-population=")]
    minimum = [int(a.split("=", 1)[1]) for a in sys.argv[1:] if a.startswith("--min-population=")]
    if len(args) != 4:
        raise SystemExit("Uso: build_places.py [--min-population=N] allCountries.zip countries.json babel_dir out_dir")
    main(*args, min_population=minimum[0] if minimum else 0)
