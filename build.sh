#!/bin/bash
# Marstek Tray (unofficial): csc из .NET Framework 4.x (есть в любой Windows 10/11) -> build/MarstekTray.exe
# Как у Heat / Unbound (VirusTotal): -optimize-, -platform:x64, имя сборки без пробелов (= имя файла в -out).
set -e
HERE="$(cd "$(dirname "$0")" && pwd)"
NET=/c/Windows/Microsoft.NET/Framework64/v4.0.30319
ICON=""
[ -f "$HERE/res/app.ico" ] && [ "$NOICON" != "1" ] && ICON="-win32icon:$(cygpath -w "$HERE/res/app.ico")"
OUTNAME="${OUTNAME:-MarstekTray}"
OUTDIR="${OUTDIR:-build}"   # OUTDIR=build-top5 bash build.sh -> своя папка сборки
mkdir -p "$HERE/$OUTDIR"
MSYS_NO_PATHCONV=1 "$NET/csc.exe" -nologo -optimize- -platform:x64 -target:winexe $ICON $DEFINE \
  -win32manifest:"$(cygpath -w "$HERE/src/app.manifest")" \
  -out:"$(cygpath -w "$HERE/$OUTDIR/$OUTNAME.exe")" \
  -resource:"$(cygpath -w "$HERE/web/index.html")",index.html \
  -resource:"$(cygpath -w "$HERE/res/stancii/stancii.json")",stancii.json \
  $(for f in "$HERE"/res/stancii/*.png; do echo "-resource:$(cygpath -w "$f"),stancii.$(basename "$f")"; done) \
  -r:System.Web.Extensions.dll -r:System.Drawing.dll -r:System.Windows.Forms.dll -r:System.Xaml.dll \
  -r:"$(cygpath -w "$NET/WPF/PresentationCore.dll")" -r:"$(cygpath -w "$NET/WPF/PresentationFramework.dll")" \
  -r:"$(cygpath -w "$NET/WPF/WindowsBase.dll")" -r:"$(cygpath -w "$NET/WPF/WindowsFormsIntegration.dll")" \
  $(for f in "$HERE"/src/*.cs; do cygpath -w "$f"; done)
ls -l "$HERE/$OUTDIR/$OUTNAME.exe"
