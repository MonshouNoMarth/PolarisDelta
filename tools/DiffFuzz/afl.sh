#!/usr/bin/env bash
# AFL++ sobre la referencia en C (oracle.c + libswe) con ASan y UBSan: busca errores de memoria con entradas arbitrarias, no
# solo válidas. Uso: tools/DiffFuzz/afl.sh [segundos]. Requiere afl++ (y haber pasado SANITIZE=1 tools/DiffFuzz/run.sh).
# Son esperables avisos «outside the range of representable values»: libswe no valida números desmesurados.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
work="${DIFFFUZZ_WORK:-${TMPDIR:-/tmp}/polarisdelta-difffuzz}"
swe="$work/libswe_san"
[ -d "$swe" ] || { echo "Falta $swe: ejecuta antes SANITIZE=1 tools/DiffFuzz/run.sh" >&2; exit 1; }
rm -rf "$work/afl"
mkdir -p "$work/afl/in"
for op in P H F U J G A T; do
  grep -m1 "^$op " "$here/../../tests/PolarisDelta.Core.Tests/Data/differential.txt" | cut -d'|' -f1 > "$work/afl/in/$op.txt"
done
echo "Z 2451545 1 40 -3" > "$work/afl/in/Z.txt"
echo "Q 10 1 70 0.5" > "$work/afl/in/Q.txt"
AFL_USE_ASAN=1 AFL_USE_UBSAN=1 afl-clang-fast -g -O1 -w -I"$swe" -o "$work/afl/oracle" "$here/oracle.c" \
  "$swe"/{swecl,swedate,swehel,swehouse,swejpl,swemmoon,swemplan,sweph,swephlib}.c -lm -ldl
AFL_SKIP_CPUFREQ=1 AFL_I_DONT_CARE_ABOUT_MISSING_CRASHES=1 AFL_NO_UI=1 \
  afl-fuzz -t 3000 -m none -V "${1:-60}" -i "$work/afl/in" -o "$work/afl/out" -- "$work/afl/oracle" "$work/ephe" > "$work/afl/log.txt" 2>&1
grep -E "execs_done|edges_found|saved_crashes|saved_hangs" "$work/afl/out/default/fuzzer_stats"
echo "Casos guardados en $work/afl/out/default/crashes"
