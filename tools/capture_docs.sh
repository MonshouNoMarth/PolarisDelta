#!/usr/bin/env bash
# Regenera las capturas de docs/img que se obtienen por línea de comandos (las usan README.md y docs/MANUAL.md).
#
#   GODOT=/ruta/godot tools/capture_docs.sh [nombre…]
#
# Necesita Godot 4.8 .NET, el proyecto compilado e importado, xvfb-run, ImageMagick y Python 3 con
# Pillow. Usa un perfil vacío para que las capturas no dependan de las cartas ni los ajustes de quien las genera.
# Las de menús y formularios (07-carta-nueva, 08-buscar-ciudad, 16-exportar) se toman a mano: la aplicación en un Xvfb de
# 3360x1960, clics y teclas con xdotool e `import -window root` (el primer clic solo da el foco a la ventana).
set -euo pipefail
cd "$(dirname "$0")/.."
godot="${GODOT:-godot}"
out="$PWD/docs/img"
profile="$(mktemp -d)"
trap 'rm -rf "$profile"' EXIT
mkdir -p "$out"

now=2461397.0       # 2026-12-22 12:00 UT
eclipse=2461265.27  # 2026-08-12 18:28 UT, la sombra del eclipse total llega a España

capture() {
    local name="$1"
    shift
    if [[ ${#wanted[@]} -gt 0 && " ${wanted[*]} " != *" $name "* ]]; then return; fi
    HOME="$profile" xvfb-run -a -s "-screen 0 3360x1960x24" "$godot" --path . --rendering-driver opengl3 \
        --resolution 3360x1960 -- --screenshot="$out/$name.png" "$@" >"$profile/$name.log" 2>&1 ||
        { cat "$profile/$name.log" >&2; exit 1; }
    mogrify -strip +dither -colors 256 "PNG8:$out/$name.png"
    echo "$name"
}

wanted=("$@")
capture 01-mundial          --module=world --jd=$now
capture 02-pais-fundacion   --module=country --foundation=es-1978 --jd=$now
capture 03-ciudad           --module=city --jd=$now
capture 04-natal            --module=natal
capture 05-transitos        --module=transits --jd=$now
capture 06-planeta-fijado   --module=transits --jd=$now --select=Saturn
capture 09-ciclos-mundial   --module=world --cycles --jd=$now
capture 10-ciclos-transitos --module=transits --cycles --jd=$now
capture 11-eclipses         --module=world --eclipses --jd=$now
capture 12-mapa             --module=city --map --jd=$now
capture 13-mapa-eclipse     --module=city --map --map-zoom=4 --local-space --jd=$eclipse
capture 14-estrellas        --module=natal --stars
capture 15-sideral          --module=natal --sidereal
capture 17-tema-claro       --module=transits --jd=$now --theme=light
capture 18-tema-noche       --module=transits --jd=$now --theme=night
capture 19-acerca-de        --module=transits --jd=$now --about
capture 20-revolucion-solar --module=solarreturn --return-year=2026
capture 21-revolucion-sobre-natal --module=solarreturn --return-year=2026 --return-over-natal
capture 23-revolucion-lunar --module=solarreturn --return-lunar --jd=$now
capture 22-progresiones    --module=progressions --jd=$now

python3 tools/annotate_overview.py "$out"  # 00-partes, sobre 05-transitos
