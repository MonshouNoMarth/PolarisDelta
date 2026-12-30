#!/usr/bin/env bash
# Pruebas de mutación de src/Core con Stryker.NET, sobre una copia del repositorio.
# Uso: tools/mutation.sh "**/Astro/*.cs **/Layout/*.cs"   (requiere: dotnet tool install -g dotnet-stryker --version 5.2.0)
# Deja el informe en $MUTATION_WORK/out. Excluye los tests de los catálogos y la comparación larga del precálculo (minutos por
# mutante): la puntuación es, por tanto, un mínimo.
set -euo pipefail
root="$(cd "$(dirname "$0")/.." && pwd)"
work="${MUTATION_WORK:-$(mktemp -d)}"
mkdir -p "$work/copy/data"
cd "$root"
git ls-files -co --exclude-standard | grep -vE '^(docs/|fonts/|data/geo/|src/Presentation|tools/|"?Polaris)' | tar cf - -T - | tar xf - -C "$work/copy"
ln -sfn "$root/data/geo" "$work/copy/data/geo"
cd "$work/copy/tests/PolarisDelta.Core.Tests"
python3 - "${1:-**/Astro/*.cs}" <<'PY'
import json, sys
slow = "PlaceCatalog BundledFiles FoundationLibrary WorldOutline TimelineAccuracy ZeroAllocation".split()
json.dump({"stryker-config": {
    "project": "PolarisDelta.Core.csproj", "reporters": ["json", "html"], "concurrency": 2, "coverage-analysis": "perTest",
    "configuration": "Release", "additional-timeout": 8000, "mutate": sys.argv[1].split(),
    "test-case-filter": "&".join("FullyQualifiedName!~" + s for s in slow)}}, open("stryker-config.json", "w"))
PY
dotnet-stryker -O "$work/out"
