#!/bin/sh
# Builds SkyForceAccess.dll (net35 profile, against the game's assemblies) and the 32-bit speech server.
# MANAGED: game's *_Data/Managed folder, CORE: BepInEx/core, OUT: output folder; SRC defaults to ../src.
# Needs Mono (mcs) with the 4.0 reference assemblies, e.g. Ubuntu package mono-devel.
set -e
SRC="${SRC:-$(dirname "$0")/../src}"
: "${MANAGED:?}" "${CORE:?}" "${OUT:?}"
mkdir -p "$OUT"
M="$MANAGED"
mcs -nologo -nostdlib -noconfig -target:library -optimize+ -langversion:5 -warn:1 -codepage:utf8 \
  -out:"$OUT/SkyForceAccess.dll" \
  -r:"$M/mscorlib.dll" -r:"$M/System.dll" -r:"$M/System.Core.dll" -r:"$M/System.Xml.dll" \
  -r:"$M/UnityEngine.dll" -r:"$M/UnityEngine.UI.dll" -r:"$M/UnityEngine.Networking.dll" \
  -r:"$M/Assembly-CSharp.dll" -r:"$M/Assembly-CSharp-firstpass.dll" -r:"$M/Rewired_Core.dll" \
  -r:"$CORE/BepInEx.dll" -r:"$CORE/0Harmony.dll" \
  -recurse:"$SRC/Mod/*.cs"
API=/usr/lib/mono/4.0-api
mcs -nologo -nostdlib -noconfig -target:exe -platform:x86 -optimize+ -langversion:5 -warn:1 -codepage:utf8 \
  -out:"$OUT/SkyForceAccessSpeech.exe" \
  -r:"$API/mscorlib.dll" -r:"$API/System.dll" -r:"$API/System.Core.dll" \
  -recurse:"$SRC/Speech/*.cs"
# Helper for On Demand Scene Description: any CPU (64-bit on 64-bit Windows), .NET Framework 4.5+
API=/usr/lib/mono/4.5-api
mcs -nologo -nostdlib -noconfig -target:exe -optimize+ -langversion:5 -warn:1 -codepage:utf8 \
  -out:"$OUT/SkyForceAccessScene.exe" \
  -r:"$API/mscorlib.dll" -r:"$API/System.dll" -r:"$API/System.Core.dll" -r:"$API/System.Drawing.dll" \
  -r:"$API/System.Web.Extensions.dll" -r:"$API/System.IO.Compression.dll" -r:"$API/System.IO.Compression.FileSystem.dll" \
  -recurse:"$SRC/Scene/*.cs"
cp "$SRC/Scene/catalog.json" "$OUT/catalog.json"
echo "Build OK"
