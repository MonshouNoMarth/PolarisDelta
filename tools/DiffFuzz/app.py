"""De extremo a extremo: arranca la aplicación real (Godot) en instantes aleatorios, exporta su tabla a CSV y la compara con
Swiss Ephemeris C. Comprueba lo que ve el usuario, después del precálculo interpolado y de la interfaz.

Uso: GODOT=/ruta/godot python3 tools/DiffFuzz/app.py [arranques] [semilla]   (antes, tools/DiffFuzz/run.sh y compilar el proyecto)
"""
import csv
import os
import random
import subprocess
import sys
import tempfile
from concurrent.futures import ThreadPoolExecutor
from pathlib import Path

ROOT = Path(__file__).resolve().parents[2]
WORK = os.environ.get("DIFFFUZZ_WORK", os.path.join(tempfile.gettempdir(), "polarisdelta-difffuzz"))
GODOT = os.environ.get("GODOT", "godot")
MADRID = (40.4165, -3.70256)  # ciudad por defecto
LAHIRI = 1  # ayanamsa por defecto
BODIES = {"Sol": 0, "Luna": 1, "Mercurio": 2, "Venus": 3, "Marte": 4, "Júpiter": 5, "Saturno": 6, "Urano": 7, "Neptuno": 8,
          "Plutón": 9, "Nodo N. medio": 10, "Nodo N. verd.": 11, "Lilith media": 12, "Lilith osc.": 13, "Eris": 146199}
SIGNS = ["Aries", "Tauro", "Géminis", "Cáncer", "Leo", "Virgo", "Libra", "Escorpio", "Sagitario", "Capricornio", "Acuario", "Piscis"]
HOUSES = ["I", "II", "III", "IV", "V", "VI", "VII", "VIII", "IX", "X", "XI", "XII"]
ANGLES = {"Conjunción": 0, "Sextil": 60, "Cuadratura": 90, "Trígono": 120, "Oposición": 180}


def ask(queries):
    env = dict(os.environ)
    out = subprocess.run([f"{WORK}/oracle", f"{WORK}/ephe"], input="\n".join(queries) + "\n", capture_output=True, text=True, env=env, check=True)
    return [list(map(float, line.split()[1:])) for line in out.stdout.splitlines()]


def wrap(d):
    return abs((d + 180) % 360 - 180)


def launch(case):
    number, module, jd, sidereal = case
    with tempfile.TemporaryDirectory() as home:
        path = os.path.join(home, "out.csv")
        args = [GODOT, "--headless", "--path", str(ROOT), "--", f"--module={module}", f"--jd={jd!r}", f"--export-csv={path}"]
        log = subprocess.run(args + (["--sidereal"] if sidereal else []), capture_output=True, text=True, timeout=120,
                             env={**os.environ, "HOME": home, "DOTNET_CLI_HOME": os.environ.get("HOME", home)})
        if not os.path.exists(path):
            raise SystemExit(f"La aplicación no exportó el CSV: {log.stdout[-800:]} {log.stderr[-800:]}")
        with open(path, encoding="utf-8-sig", newline="") as f:
            return case, list(csv.DictReader(f))


def check(case, rows, worst, failures):
    _, module, jd, sidereal = case
    city, sid = module == "city", LAHIRI if sidereal else -1
    where = f"{module} {'sideral' if sidereal else 'tropical'} JD {jd!r}"
    positions = [r for r in rows if r["seccion"] == "posicion"]
    if [r["elemento"] for r in positions if r["elemento"] not in BODIES] or len(positions) != len(BODIES):
        failures.append(f"{where}: faltan cuerpos")
    names = [r["elemento"] for r in positions]
    exact = ask([f"P {jd!r} {BODIES[n]} {sid} {int(city)} {MADRID[0]} {MADRID[1]} 0" for n in names]
                + [f"H {jd!r} {sid} {MADRID[0]} {MADRID[1]} @P"])
    cusps = exact[-1]
    values = 0

    def measure(what, error, limit):
        nonlocal values
        values += 1
        worst[what] = max(worst.get(what, 0), error)
        if error > limit:
            failures.append(f"{where}: {what} {error:.3f}")

    lon = {}
    for r, e in zip(positions, exact):
        lon[r["elemento"]] = e[0]
        measure('longitud (")', wrap(float(r["longitud"]) - e[0]) * 3600, 3)
        measure('latitud (")', abs(float(r["latitud"]) - e[1]) * 3600, 2)
        measure('declinación (")', abs(float(r["declinacion"]) - e[5]) * 3600, 2)
        # Lo que se lee: signo y ° ' " redondeados.
        d, m, s = (int(x) for x in r["en_signo"].replace('"', "").replace("°", " ").replace("'", " ").split())
        measure('signo y ° \' " (")', wrap(SIGNS.index(r["signo"]) * 30 + d + m / 60 + s / 3600 - e[0]) * 3600, 3.5)
        if abs(e[3]) > 1e-3 and (r["movimiento"] == "Rx") != (e[3] < 0) and r["elemento"] != "Lilith osc.":
            failures.append(f"{where}: {r['elemento']} {r['movimiento']} con velocidad {e[3]}")
        if city:
            house = min(range(12), key=lambda i: (e[0] - cusps[i]) % 360)
            if HOUSES.index(r["casa"]) != house and min(wrap(e[0] - c) for c in cusps[:12]) > 3 / 3600:
                failures.append(f"{where}: {r['elemento']} en casa {r['casa']}")
    for r in rows:
        if r["seccion"] == "cuspide" and r["elemento"] in HOUSES:
            measure('cúspides (")', wrap(float(r["longitud"]) - cusps[HOUSES.index(r["elemento"])]) * 3600, 1)
        elif r["seccion"] == "aspecto":
            kind = next(k for k in ANGLES if f" {k} " in r["elemento"])
            a, b = r["elemento"].split(f" {kind} ")
            orb = abs(wrap(lon[a] - lon[b]) - ANGLES[kind])
            measure('orbe de los aspectos (")', abs(orb - float(r["orbe"])) * 3600, 5)
    return values


def main():
    count, seed = int(sys.argv[1]) if len(sys.argv) > 1 else 24, int(sys.argv[2]) if len(sys.argv) > 2 else 1
    rnd = random.Random(seed)
    cases = [(i, rnd.choice(["world", "city"]), rnd.choice([rnd.uniform(2159500, 2597500), rnd.uniform(2415020, 2470000)]), rnd.random() < 0.5)
             for i in range(count)]
    worst, failures, values = {}, [], 0
    with ThreadPoolExecutor(4) as pool:
        for case, rows in pool.map(launch, cases):
            values += check(case, rows, worst, failures)
    for what, error in worst.items():
        print(f"| {what} | {error:.3f} |")
    print(f"{count} arranques, {values} valores comparados, {len(failures)} fallos")
    print("\n".join(failures[:20]))
    return 1 if failures else 0


if __name__ == "__main__":
    sys.exit(main())
