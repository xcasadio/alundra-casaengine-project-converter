#!/bin/bash
# Critic's independent re-extraction (fresh folder, byte-exact rename, nothing written in the repo, the submodule, the remaster or data-extracted).
set -u
C="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/eC-dry-critic"
SRC="D:/development/repo/alundra-casaengine-project-converter/alundra-datas-analyser"
GAME="D:/development/repo/Alundra Remake/Alundra (France)/Alundra (France)_extracted"
OUT="$C/extract-new2"
LOG="$C/critic-run.log"
: > "$LOG"
say() { echo "[$(date +%H:%M:%S)] $*" | tee -a "$LOG"; }

say "game dir newest file before: $(find "$GAME" -type f -printf '%T@ %p\n' 2>/dev/null | sort -n | tail -1)"
say "step 1: git archive HEAD ($(git -C "$SRC" rev-parse --short HEAD))"
rm -rf "$C/dry" "$OUT" "$C/run"
mkdir -p "$C/dry/src" "$OUT" "$C/run"
git -C "$SRC" archive HEAD AlundraTools Directory.Build.props | tar -x -C "$C/dry/src"
say "step 2: byte rename"
python -I "$C/rename_exporter.py" "$C/dry/src/AlundraTools/AlundraDataExtractor/TiledMapExporter.cs" | tee -a "$LOG"
say "step 3: build Release"
dotnet build "$C/dry/src/AlundraTools/AlundraDataExtractor/AlundraDataExtractor.csproj" -c Release -nologo -v q >> "$LOG" 2>&1
say "build exit: $?"
say "step 4: extract"
cp "$C/dry/src/AlundraTools/AlundraTools/EntityNames.csv" "$C/run/EntityNames.csv"
cd "$C/run" || exit 1
START=$(date +%s)
dotnet "$C/dry/src/AlundraTools/AlundraDataExtractor/bin/Release/net9.0-windows/AlundraDataExtractor.dll" "$GAME" "$OUT" > "$C/extract-stdout2.log" 2>&1
say "extract exit: $? after $(( $(date +%s) - START )) s"
say "files: $(find "$OUT" -type f | wc -l)"
say "game dir newest file after: $(find "$GAME" -type f -printf '%T@ %p\n' 2>/dev/null | sort -n | tail -1)"
say "done"
