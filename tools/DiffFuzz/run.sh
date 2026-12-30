#!/usr/bin/env bash
# Pruebas diferenciales con entradas aleatorias: PolarisDelta.Core frente a Swiss Ephemeris C 2.10.03.
# Uso: tools/DiffFuzz/run.sh [semilla] [escala] [dominio,dominio…]
# SANITIZE=1 compila la referencia con ASan y UBSan: cualquier acceso indebido o comportamiento indefinido la detiene. En vez de
# la holgura de oracle_pad.h (escondería otros desbordamientos) se corrige en una copia la única reserva que se queda corta.
# Requiere gcc, python3 con pip y .NET 10. Descarga el código oficial de libswe (paquete fuente de pyswisseph en PyPI).
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
root="$(cd "$here/../.." && pwd)"
work="${DIFFFUZZ_WORK:-${TMPDIR:-/tmp}/polarisdelta-difffuzz}"
mkdir -p "$work/ephe/ast136"

oracle="$work/oracle"
flags=(-O2 -include "$here/oracle_pad.h")
if [ -n "${SANITIZE:-}" ]; then
  oracle="$work/oracle_san"
  flags=(-O1 -g -fno-omit-frame-pointer -fsanitize=address,undefined -fno-sanitize-recover=all)
  export ASAN_OPTIONS=detect_leaks=0 UBSAN_OPTIONS=print_stacktrace=1
fi

if [ ! -x "$oracle" ] || [ "$here/oracle.c" -nt "$oracle" ] || [ "$here/oracle_pad.h" -nt "$oracle" ] ||
  [ "$here/run.sh" -nt "$oracle" ]; then
  if [ ! -d "$work/src" ]; then
    python3 -m pip download -q pyswisseph==2.10.3.2 --no-deps --no-binary :all: -d "$work"
    echo "c54c305e83dbd5d2b71e58d8a69d8ee41de24c4d3328ce09e2af860a3537624d  $work/pyswisseph-2.10.3.2.tar.gz" | sha256sum -c --quiet
    mkdir -p "$work/src.tmp"
    tar xzf "$work"/pyswisseph-2.10.3.2.tar.gz -C "$work/src.tmp" --strip-components=1
    mv "$work/src.tmp" "$work/src"
  fi
  swe="$work/src/libswe"
  if [ -n "${SANITIZE:-}" ]; then
    rm -rf "$work/libswe_san"
    cp -r "$swe" "$work/libswe_san"
    swe="$work/libswe_san"
    python3 - "$swe/sweph.c" <<'PY'
import sys
path = sys.argv[1]
text = open(path, encoding="latin-1").read()
old = "pdp->segp = (double *) malloc((size_t) pdp->ncoe * 3 * 8)"
assert text.count(old) == 1
open(path, "w", encoding="latin-1").write(text.replace(old, "pdp->segp = (double *) malloc((size_t) 100 * 3 * 8)"))
PY
  fi
  gcc "${flags[@]}" -w -I"$swe" -o "$oracle" "$here/oracle.c" \
    "$swe"/{swecl,swedate,swehel,swehouse,swejpl,swemmoon,swemplan,sweph,swephlib}.c -lm -ldl
fi

# El oráculo no ve ephe/swe_deltat.txt: usa la tabla de ΔT compilada en la biblioteca, así que ese fichero también se comprueba.
ln -sf "$root"/ephe/*.se1 "$root/ephe/sefstars.txt" "$root/ephe/seasnam.txt" "$work/ephe/"
ln -sf "$root"/ephe/ast136/*.se1 "$work/ephe/ast136/"

export DIFFFUZZ_ZONES="$here/zones.py"
dotnet build -c Release -v q --nologo "$here/DiffFuzz.csproj" >&2
exec "$here/bin/Release/net10.0/DiffFuzz" "$oracle" "$root/ephe" "$work/ephe" "${1:-1}" "${2:-1}" ${3:+"$3"}
