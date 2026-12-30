#!/bin/sh
# Builds the mod and packs the release ZIP and the source ZIP into dist/.
# MANAGED: game's *_Data/Managed folder, BEPINEX: unpacked BepInEx 5.4.23.2 win_x86 package.
set -e
: "${MANAGED:?}" "${BEPINEX:?}"
ROOT="$(cd "$(dirname "$0")/.." && pwd)"
OUT="${OUT:-$ROOT/dist/build}"
MANAGED="$MANAGED" CORE="$BEPINEX/BepInEx/core" OUT="$OUT" sh "$ROOT/tools/build.sh"
python3 "$ROOT/tools/build_release.py" "$BEPINEX" "$OUT"
VER=$(sed -n 's/.*Version = "\([^"]*\)".*/\1/p' "$ROOT/src/Mod/Core/Texts.cs" | head -1)
cd "$ROOT"
rm -f "dist/SFRLD-Access-$VER-source.zip"
git ls-files -z | grep -zv '^download/' | xargs -0 zip -q -X "dist/SFRLD-Access-$VER-source.zip"
echo "dist/SFRLD-Access-$VER-source.zip"
