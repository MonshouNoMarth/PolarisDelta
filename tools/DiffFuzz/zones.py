"""Oráculo de zonas horarias: la implementación de Python (zoneinfo) sobre la misma base IANA del sistema.

Entrada: líneas «zona|AAAA-MM-DDTHH:MM:SS». Salida: «gap» si la hora no existe, o los desfases UTC en segundos (uno, o dos si
la hora se repite; primero el de horario estándar, es decir, el menor).
"""
import sys
from datetime import datetime, timezone
from zoneinfo import ZoneInfo

for line in sys.stdin:
    zone, text = line.strip().split("|")
    tz, wall = ZoneInfo(zone), datetime.fromisoformat(text)
    offsets = []
    for fold in (0, 1):
        t = wall.replace(tzinfo=tz, fold=fold)
        if t.astimezone(timezone.utc).astimezone(tz).replace(tzinfo=None) == wall:
            offsets.append(int(t.utcoffset().total_seconds()))
    print(" ".join(map(str, sorted(set(offsets)))) or "gap")
