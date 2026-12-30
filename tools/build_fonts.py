#!/usr/bin/env python3
"""Genera las fuentes de fonts/ (las usa InstrumentTheme). Determinista. Necesita fonttools.

    python3 tools/build_fonts.py /ruta/a/originales

Originales (los cuatro con licencia SIL OFL 1.1, sin nombre reservado):
  JetBrainsMono-Regular.ttf   github.com/JetBrains/JetBrainsMono, v2.304, fonts/ttf/
  NotoSansMono[wdth,wght].ttf github.com/google/fonts, ofl/notosansmono/
  NotoSansSymbols[wght].ttf   github.com/google/fonts, ofl/notosanssymbols/
  NotoSansSymbols2-Regular.ttf github.com/google/fonts, ofl/notosanssymbols2/

JetBrainsMono-Regular.ttf se copia tal cual. PolarisDeltaSymbols.ttf reúne lo que le falta: los símbolos astronómicos
(Noto Sans Symbols y Symbols 2) y letras con diacríticos de los nombres de GeoNames (Noto Sans Mono, mismo avance).
"""
import hashlib
import shutil
import sys
import tempfile
from pathlib import Path

from fontTools import subset
from fontTools.merge import Merger
from fontTools.pens.boundsPen import BoundsPen
from fontTools.pens.transformPen import TransformPen
from fontTools.pens.ttGlyphPen import TTGlyphPen
from fontTools.ttLib import TTFont
from fontTools.ttLib.tables._g_l_y_f import Glyph
from fontTools.varLib.instancer import instantiateVariableFont

SOURCES = {
    "JetBrainsMono-Regular.ttf": "a0bf60ef0f83c5ed4d7a75d45838548b1f6873372dfac88f71804491898d138f",
    "NotoSansSymbols[wght].ttf": "f7e7e04b4a24b6c78893d50cbfd2b2f6cae49617ab047bfef668d252adb128f7",
    "NotoSansSymbols2-Regular.ttf": "7d5fb73b7ca67a6798101741f5d280a3d016a56a197afcd4199dbb57b4b82a21",
    "NotoSansMono[wdth,wght].ttf": "2cb2adb378a8f574213e23df697050b83c54c27df465a2015552740b2769a081",
}
# Nodos, aspectos, Luna, planetas, signos, Lilith y sextil.
SYMBOLS = [0x260A, 0x260C, 0x260D, 0x263D, *range(0x263F, 0x2654), 0x26B8, 0x26B9]
# Sol, pausa y Eris.
SYMBOLS2 = [0x2609, 0x275A, 0x2BF0]
# ʻ, marcas combinantes, latín extendido adicional y ℞.
LETTERS = [0x02BB, *range(0x0300, 0x0370), *range(0x1E00, 0x1F00), 0x211E]
TEXT_PRESENTATION = 0xFE0E
# Noto no iguala el tamaño de estos símbolos con el del resto.
SCALES = {0x2640: 1.12, 0x2641: 1.12, 0x2642: 1.18, 0x26B8: 1.14, 0x263F: 0.95, 0x2BF0: 0.74}
MIDDLE = 365  # Altura media de las mayúsculas y cifras de JetBrains Mono (730 / 2).


def reduced(source: Path, codes: list[int], folder: Path) -> str:
    font = TTFont(source, recalcTimestamp=False)
    if "fvar" in font:
        font = instantiateVariableFont(font, {a.axisTag: 400 if a.axisTag == "wght" else 100 for a in font["fvar"].axes})
    options = subset.Options(layout_features=[], hinting=False, notdef_outline=True, name_IDs=[1, 2, 3, 4, 5, 6])
    options.drop_tables += ["STAT", "GDEF", "GPOS", "GSUB", "MATH", "meta", "vhea", "vmtx", "VORG", "gasp", "prep", "cvt ", "fpgm"]
    subsetter = subset.Subsetter(options)
    subsetter.populate(unicodes=codes)
    subsetter.subset(font)
    path = folder / source.name
    font.save(path)
    return str(path)


def fit(font: TTFont, codes: list[int]) -> None:
    """Escala los símbolos de SCALES y centra todos en la altura media de las cifras."""
    glyphs, cmap, metrics = font.getGlyphSet(), font.getBestCmap(), font["hmtx"]
    fitted = {}
    for code in codes:
        name, scale = cmap[code], SCALES.get(code, 1.0)
        bounds = BoundsPen(glyphs)
        glyphs[name].draw(bounds)
        x_min, y_min, _, y_max = bounds.bounds
        assert not font["glyf"][name].isComposite(), name
        pen = TTGlyphPen(None)
        glyphs[name].draw(TransformPen(pen,
                                       (scale, 0, 0, scale, 0, MIDDLE - scale * (y_min + y_max) / 2)))
        fitted[name] = pen.glyph(), (round(metrics[name][0] * scale), round(x_min * scale))
    for name, (glyph, metric) in fitted.items():
        glyph.recalcBounds(font["glyf"])
        font["glyf"][name] = glyph
        metrics[name] = metric


def main() -> None:
    folder = Path(sys.argv[1])
    out = Path(__file__).resolve().parent.parent / "fonts"
    out.mkdir(exist_ok=True)
    for name, expected in SOURCES.items():
        found = hashlib.sha256((folder / name).read_bytes()).hexdigest()
        if found != expected:
            sys.exit(f"{name}: SHA-256 {found}, se esperaba {expected}")

    base_path = folder / "JetBrainsMono-Regular.ttf"
    shutil.copyfile(base_path, out / base_path.name)
    base = TTFont(base_path)
    present = base.getBestCmap()
    letters = [c for c in LETTERS if c not in present]
    with tempfile.TemporaryDirectory() as temp:
        parts = [reduced(folder / name, codes, Path(temp)) for name, codes in (
            ("NotoSansMono[wdth,wght].ttf", letters),
            ("NotoSansSymbols[wght].ttf", SYMBOLS),
            ("NotoSansSymbols2-Regular.ttf", SYMBOLS2))]
        font = Merger().merge(parts)
    fit(font, SYMBOLS + SYMBOLS2)

    # Selector de variación de texto (los signos lo llevan para no caer en la fuente emoji): glifo vacío de ancho 0.
    order = font.getGlyphOrder() + ["uniFE0E"]
    font["glyf"]["uniFE0E"] = Glyph()
    font["hmtx"]["uniFE0E"] = (0, 0)
    font.setGlyphOrder(order)
    for table in font["cmap"].tables:
        if table.isUnicode():
            table.cmap[TEXT_PRESENTATION] = "uniFE0E"

    # Mismas métricas verticales que la fuente base: Godot toma el máximo de todas para el alto de línea.
    for tag, fields in (("hhea", ("ascent", "descent", "lineGap")),
                        ("OS/2", ("sTypoAscender", "sTypoDescender", "sTypoLineGap", "usWinAscent", "usWinDescent"))):
        for field in fields:
            setattr(font[tag], field, getattr(base[tag], field))

    names = font["name"]
    names.names = []
    for name_id, text in ((0, "Copyright 2022 The Noto Project Authors"), (1, "Polaris Delta Symbols"), (2, "Regular"),
                          (3, "PolarisDeltaSymbols-1"), (4, "Polaris Delta Symbols"), (5, "Version 1.000"),
                          (6, "PolarisDeltaSymbols"), (13, "SIL Open Font License, Version 1.1"),
                          (14, "https://scripts.sil.org/OFL")):
        names.setName(text, name_id, 3, 1, 0x409)
    font["head"].created = font["head"].modified = base["head"].modified
    font.recalcTimestamp = False
    font.save(out / "PolarisDeltaSymbols.ttf")


if __name__ == "__main__":
    main()
