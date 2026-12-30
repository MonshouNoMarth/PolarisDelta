#!/usr/bin/env bash
# Genera los paquetes descargables de Polaris Delta (los que se adjuntan a una versión publicada).
#
#   GODOT=/ruta/godot [RCODESIGN=/ruta/rcodesign] tools/package.sh [linux] [windows] [macos]
#
# Sin argumentos genera los tres. Deja en dist/:
#   PolarisDelta-<versión>-linux-x86_64.tar.gz
#   PolarisDelta-<versión>-windows-x86_64.zip
#   PolarisDelta-<versión>-macos-universal.zip
#   SHA256SUMS.txt
#
# Necesita Godot 4.8 .NET con sus plantillas de exportación, el SDK de .NET 10, zip y unzip. El paquete de macOS
# necesita además rcodesign (https://github.com/indygreg/apple-platform-rs): tras añadir ephe/ y data/ a la aplicación
# hay que firmarla, aunque sea sin identidad (ad hoc), o los Mac con Apple Silicon no la abren.
#
# Cada paquete lleva el programa, ephe/, data/, las licencias y un LEEME.txt con la dirección del código fuente y el
# commit exacto del que salió (la AGPL obliga a ofrecerlo). La versión es la de project.godot (config/version).
set -euo pipefail
cd "$(dirname "$0")/.."
root="$PWD"
godot="${GODOT:-godot}"
rcodesign="${RCODESIGN:-rcodesign}"
source_url="https://github.com/MonshouNoMarth/PolarisDelta"
name="Polaris Delta"

version="$(sed -n 's/^config\/version="\(.*\)"$/\1/p' project.godot)"
[[ -n "$version" ]] || { echo "project.godot no tiene config/version." >&2; exit 1; }
commit="$(git rev-parse HEAD)"
if [[ -n "$(git status --porcelain --untracked-files=no)" ]]; then
    echo "Hay cambios sin confirmar: el paquete no correspondería a ningún commit." >&2
    [[ "${ALLOW_DIRTY:-}" == 1 ]] || exit 1
    commit="$commit (con cambios sin confirmar)"
fi

platforms=("$@")
[[ ${#platforms[@]} -gt 0 ]] || platforms=(linux windows macos)

# Los binarios de datos deben ser los anotados: un paquete no se genera con efemérides o datos alterados.
sha256sum --check --quiet SHA256SUMS

dist="$root/dist"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
mkdir -p "$dist"

dotnet build "$name.csproj" -c ExportRelease --nologo -v quiet
"$godot" --headless --path . --import >"$work/import.log" 2>&1 || { cat "$work/import.log" >&2; exit 1; }

export_preset() {  # preset, fichero de salida
    mkdir -p "$(dirname "$2")"
    "$godot" --headless --path . --export-release "$1" "$2" >"$work/export.log" 2>&1 || true
    [[ -s "$2" ]] || { cat "$work/export.log" >&2; echo "La exportación de $1 no ha generado $2." >&2; exit 1; }
}

add_files() {  # carpeta de ephe/ y data/, carpeta de licencias y LEEME, texto de cómo abrirlo
    mkdir -p "$1" "$2/licencias"
    cp -R ephe data "$1/"
    rm -f "$1/data/geo/LEEME.md"
    cp LICENSE-AGPL "$2/licencias/"
    cp ephe/LICENSE-SWISSEPH.txt licenses/* "$2/licencias/"
    cat >"$2/LEEME.txt" <<TXT
Polaris Delta $version
Astrología técnica: posiciones, casas, aspectos, tránsitos, ciclos, eclipses y estrellas fijas con Swiss Ephemeris.

CÓMO ABRIRLO
$3

El programa funciona sin conexión y no instala nada. Tus cartas se guardan en tu carpeta de usuario
(PolarisDelta/CNatales.db), no en esta carpeta. Conviene tener unos 2 GB de memoria libre.

Manual de uso: $source_url/blob/master/docs/MANUAL.md

LICENCIA Y CÓDIGO FUENTE
Copyright © 2026 MonshouNoMarth. Software libre bajo la GNU Affero General Public License, versión 3
(licencias/LICENSE-AGPL), sin ninguna garantía. Puedes usarlo, estudiarlo, modificarlo y redistribuirlo; si lo
redistribuyes, debes ofrecer también el código fuente bajo la misma licencia.

Código fuente de este paquete:
  $source_url
  commit $commit

Componentes y datos de terceros (textos completos en licencias/ y en el botón «Acerca de» del programa):
  Swiss Ephemeris (Astrodienst AG), AGPL: carpeta ephe/, con su aviso en ephe/LICENSE-SWISSEPH.txt
  SwissEphNet (Yan Grenier), GPL 2 o posterior
  Godot Engine, .NET y Microsoft.Data.Sqlite, MIT; SQLitePCLRaw, Apache 2.0; SQLite, dominio público
  JetBrains Mono y Noto Sans (subconjunto), SIL Open Font License 1.1
  GeoNames (https://www.geonames.org), localidades, Creative Commons Attribution 4.0; filtradas y convertidas
  Natural Earth, costas y fronteras, dominio público
  Base de datos de zonas horarias IANA, dominio público
  Unicode CLDR, nombres de países, Unicode License
TXT
}

for platform in "${platforms[@]}"; do
    case "$platform" in
    linux)
        folder="PolarisDelta-$version-linux-x86_64"
        stage="$work/$folder"
        export_preset Linux "$stage/$name.x86_64"
        add_files "$stage" "$stage" "Descomprime la carpeta entera y ejecuta «$name.x86_64». No separes el ejecutable del fichero .pck ni de las
carpetas que lo acompañan (data_…, ephe, data)."
        chmod +x "$stage/$name.x86_64"
        tar -C "$work" -czf "$dist/$folder.tar.gz" "$folder"
        ;;
    windows)
        folder="PolarisDelta-$version-windows-x86_64"
        stage="$work/$folder"
        export_preset Windows "$stage/$name.exe"
        add_files "$stage" "$stage" "Descomprime la carpeta entera (botón derecho, «Extraer todo») y abre «$name.exe». No separes el ejecutable del
fichero .pck ni de las carpetas que lo acompañan (data_…, ephe, data).
El ejecutable no va firmado: la primera vez Windows mostrará «Windows protegió su PC». Pulsa «Más información»
y «Ejecutar de todas formas»."
        (cd "$work" && zip -q -r "$dist/$folder.zip" "$folder")
        ;;
    macos)
        folder="PolarisDelta-$version-macos-universal"
        stage="$work/$folder"
        command -v "$rcodesign" >/dev/null || { echo "Falta rcodesign (variable RCODESIGN)." >&2; exit 1; }
        export_preset macOS "$work/macos.zip"
        mkdir -p "$stage"
        unzip -q "$work/macos.zip" -d "$stage"
        add_files "$stage/$name.app/Contents/Resources" "$stage" "Descomprime el fichero y arrastra «$name» a Aplicaciones.
La aplicación no está firmada por un desarrollador identificado: la primera vez macOS no la abrirá con doble clic.
Ábrela una vez, cierra el aviso, ve a Ajustes del Sistema > Privacidad y seguridad y pulsa «Abrir igualmente»
(en versiones anteriores a macOS 15: botón derecho sobre la aplicación y «Abrir»)."
        "$rcodesign" sign "$stage/$name.app" >"$work/sign.log" 2>&1 || { cat "$work/sign.log" >&2; exit 1; }
        (cd "$work" && zip -q -r -y "$dist/$folder.zip" "$folder")
        ;;
    *)
        echo "Plataforma desconocida: $platform (linux, windows o macos)." >&2
        exit 1
        ;;
    esac
    echo "$folder"
done

(cd "$dist" && sha256sum PolarisDelta-"$version"-* >SHA256SUMS.txt)
