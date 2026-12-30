#!/usr/bin/env python3
"""Numera las zonas de la ventana sobre docs/img/05-transitos.png y escribe docs/img/00-partes.png (docs/MANUAL.md).

Lo llama tools/capture_docs.sh. Necesita Pillow. Las coordenadas son las de una captura de 3360x1960.
"""
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

COLOR = (255, 214, 64)
# Rectángulo de cada zona y centro de su número, en el orden de la tabla del manual.
ZONES = [
    # Los números de la barra superior tapan los rótulos «MUNDANA», «Casas» y «Tema» (no queda hueco entre zonas): el
    # tercer valor es la semianchura de la pastilla.
    ((20, 12, 1462, 82), (76, 47), 62),
    ((1470, 12, 2644, 82), (2250, 47), 46),
    ((2652, 12, 3340, 82), (2694, 47), 42),
    ((20, 84, 1846, 150), (1886, 117)),
    ((20, 158, 1728, 1822), (80, 218)),
    ((1746, 158, 3340, 1822), (3290, 218)),
    ((20, 1828, 3340, 1876), (2240, 1814)),
    ((20, 1880, 3340, 1946), (2640, 1913)),
]


def main() -> None:
    folder = Path(sys.argv[1]) if len(sys.argv) > 1 else Path(__file__).parent.parent / "docs" / "img"
    image = Image.open(folder / "05-transitos.png").convert("RGB")
    draw = ImageDraw.Draw(image)
    font = ImageFont.load_default(46)
    for number, (box, (x, y), *wide) in enumerate(ZONES, 1):
        half = wide[0] if wide else 34
        draw.rounded_rectangle(box, 10, outline=COLOR, width=5)
        draw.rounded_rectangle((x - half, y - 34, x + half, y + 34), 34, fill=COLOR)
        draw.text((x, y), str(number), font=font, fill=(0, 0, 0), anchor="mm")
    image.quantize(256, dither=Image.Dither.NONE).save(folder / "00-partes.png")


if __name__ == "__main__":
    main()
