"""Genera data/tz/zones.tsv.gz: todos los cambios de desfase UTC de cada zona IANA, de su hora local media a 2400.

Uso: python3 tools/build_zones.py [/usr/share/zoneinfo]

Fuente: base de datos IANA (dominio público) compilada con los datos históricos completos (PACKRATDATA=backzone
PACKRATLIST=zone.tab), como la del paquete tzdata de Debian y Ubuntu. La compilación por defecto une zonas que coinciden solo
desde 1970 y pierde, por ejemplo, la hora de Ámsterdam (+0:19:32 hasta 1937): el programa lo comprueba y se niega.

Formato (texto, UTF-8), una zona por línea y ordenadas: «Zona⇥desfase inicial⇥instante:desfase⇥…», en segundos; el instante es
segundos UTC desde 1970, escrito como diferencia con el anterior. Un alias es «Alias⇥=Zona». La primera línea es «#versión».
"""
import gzip
import struct
import sys
from datetime import datetime, timedelta, timezone
from pathlib import Path
from zoneinfo import ZoneInfo, available_timezones, reset_tzpath

ROOT = Path(sys.argv[1] if len(sys.argv) > 1 else "/usr/share/zoneinfo")
OUTPUT = Path(__file__).resolve().parent.parent / "data" / "tz" / "zones.tsv.gz"
EPOCH = datetime(1970, 1, 1, tzinfo=timezone.utc)
LAST_YEAR = 2400
reset_tzpath([str(ROOT)])


def read_tzif(data):
    """Desfase inicial, transiciones [(instante, desfase)] y regla final (POSIX) del bloque de 64 bits."""
    def header(at):
        assert data[at:at + 4] == b"TZif"
        return struct.unpack(">6l", data[at + 20:at + 44])

    isutc, isstd, leap, timecnt, typecnt, charcnt = header(0)
    at = 44 + timecnt * 5 + typecnt * 6 + charcnt + leap * 8 + isstd + isutc
    isutc, isstd, leap, timecnt, typecnt, charcnt = header(at)
    at += 44
    times = struct.unpack(f">{timecnt}q", data[at:at + 8 * timecnt])
    at += 8 * timecnt
    kinds = data[at:at + timecnt]
    at += timecnt
    offsets = [struct.unpack(">lBB", data[at + 6 * i:at + 6 * i + 6])[0] for i in range(typecnt)]
    at += 6 * typecnt + charcnt + leap * 12 + isstd + isutc
    return offsets[0], [(t, offsets[k]) for t, k in zip(times, kinds)], data[at:].strip(b"\n").decode()


def expand(zone, start, last_offset):
    """Cambios posteriores a la última transición explícita, según la regla final, hasta LAST_YEAR."""
    def offset(second):
        return int((EPOCH + timedelta(seconds=second)).astimezone(zone).utcoffset().total_seconds())

    end = int((datetime(LAST_YEAR, 1, 2, tzinfo=timezone.utc) - EPOCH).total_seconds())
    result, t, current = [], start, last_offset
    while t < end:
        following = min(t + 20 * 86400, end)
        if offset(following) != current:
            lo, hi = t, following
            while hi - lo > 1:
                middle = (lo + hi) // 2
                if offset(middle) == current:
                    lo = middle
                else:
                    hi = middle
            current = offset(hi)
            result.append((hi, current))
            following = hi
        t = following
    return result


def main():
    zi = (ROOT / "tzdata.zi").read_text().splitlines()
    version = zi[0].split()[-1]
    amsterdam = ZoneInfo("Europe/Amsterdam").utcoffset(datetime(1930, 1, 1)).total_seconds()
    if amsterdam != 1172:
        sys.exit("Esta base de datos no lleva la historia anterior a 1970 (backzone): Ámsterdam en 1930 no da +0:19:32.")

    lines, seen = [], {}
    for name in sorted(available_timezones()):
        data = (ROOT / name).read_bytes()
        if data in seen:
            lines.append(f"{name}\t={seen[data]}")
            continue
        seen[data] = name
        initial, transitions, rule = read_tzif(data)
        if "," in rule:  # regla con horario de verano: sigue cambiando después de la última transición escrita
            last = transitions[-1] if transitions else (0, initial)
            transitions += expand(ZoneInfo(name), last[0], last[1])
        fields, offset, previous = [str(initial)], initial, 0
        for instant, new in transitions:
            if new == offset:
                continue  # solo cambia la abreviatura
            fields.append(f"{instant - previous}:{new}")
            offset, previous = new, instant
        lines.append(name + "\t" + "\t".join(fields))
    OUTPUT.parent.mkdir(parents=True, exist_ok=True)
    text = f"#{version}\n" + "\n".join(lines) + "\n"
    with open(OUTPUT, "wb") as raw, gzip.GzipFile(filename="", mode="wb", fileobj=raw, mtime=0, compresslevel=9) as out:
        out.write(text.encode())
    print(f"{version}: {len(lines)} zonas ({len(seen)} distintas), {OUTPUT.stat().st_size} bytes")


main()
