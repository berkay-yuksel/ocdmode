#!/bin/sh
# Linux/macOS'ta Mono ile derleme (sudo apt install mono-mcs mono-devel)
set -e
cd "$(dirname "$0")"
mkdir -p dist
REFS="-r:System.dll -r:System.Core.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll"
OPTS="-nologo -target:winexe -platform:anycpu -optimize+ -langversion:5 -win32icon:assets/app.ico $REFS"

mcs $OPTS -out:dist/OCDMode.exe src/OCDMode/*.cs src/Shared/*.cs
mcs $OPTS -out:dist/OCDMode_Setup.exe -resource:dist/OCDMode.exe,OCDMode.exe src/Setup/*.cs src/Shared/*.cs
echo "Tamam: dist/OCDMode_Setup.exe"
