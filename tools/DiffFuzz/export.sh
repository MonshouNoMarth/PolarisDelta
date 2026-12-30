#!/usr/bin/env bash
# Regenera las referencias aleatorias de los tests (tests/PolarisDelta.Core.Tests/Data/) con el oráculo.
set -euo pipefail
here="$(cd "$(dirname "$0")" && pwd)"
data="$here/../../tests/PolarisDelta.Core.Tests/Data"
mkdir -p "$data"
DIFFFUZZ_EXPORT="$data/differential.txt" "$here/run.sh" 2026 0.0125 "posiciones,casas,ayanamsa,tiempo sidéreo,UTC a JD,estrellas,calendario"
DIFFFUZZ_EXPORT_ZONES="$data/zones.txt" "$here/run.sh" 2026 0.03 "zonas horarias"
