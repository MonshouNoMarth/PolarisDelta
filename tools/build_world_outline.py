"""Genera data/geo/world.tsv.gz (costas y fronteras terrestres) a partir de Natural Earth 1:50m (dominio público).

Uso:
    python3 tools/build_world_outline.py ne_50m_coastline.geojson ne_50m_admin_0_boundary_lines_land.geojson data/geo

Fuentes: https://github.com/nvkelso/natural-earth-vector (geojson/). Formato de salida, una polilínea por línea:
    C|B <TAB> lon,lat lon,lat …      (C = costa, B = frontera; grados con 2 decimales, ~1 km)
Los puntos consecutivos que coinciden tras el redondeo se descartan. La salida gzip es determinista (mtime 0).
"""
import gzip
import json
import os
import sys


def polylines(path):
    with open(path, encoding="utf-8") as f:
        data = json.load(f)
    for feature in data["features"]:
        geometry = feature["geometry"]
        parts = geometry["coordinates"] if geometry["type"] == "MultiLineString" else [geometry["coordinates"]]
        for part in parts:
            yield part


def encode(kind, points):
    out = []
    last = None
    for lon, lat in points:
        p = "%.2f,%.2f" % (lon, lat)
        if p != last:
            out.append(p)
            last = p
    return kind + "\t" + " ".join(out) if len(out) >= 2 else None


def main():
    coast, borders, target = sys.argv[1], sys.argv[2], sys.argv[3]
    lines = []
    for kind, path in (("C", coast), ("B", borders)):
        for part in polylines(path):
            line = encode(kind, part)
            if line:
                lines.append(line)
    payload = ("\n".join(lines) + "\n").encode("utf-8")
    out_path = os.path.join(target, "world.tsv.gz")
    with open(out_path, "wb") as raw:
        with gzip.GzipFile(filename="", mode="wb", fileobj=raw, mtime=0, compresslevel=9) as gz:
            gz.write(payload)
    print("Escrito %s: %d polilíneas, %d bytes" % (out_path, len(lines), os.path.getsize(out_path)))


if __name__ == "__main__":
    main()
