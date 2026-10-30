#!/bin/bash
# Dry run of the E20.eC re-extraction (map header byte 0xA: property "C" -> "DustEffectId"), entirely in the scratchpad.
# Nothing is written in the repo, in the analyser working copy, in the remaster or in data-extracted.
# Step 1: committed HEAD of the analyser exported with git archive (read-only). Step 2: apply the rename in the COPY only
# (source line + doc line, byte-exact for the doc). Step 3: build Release in the copy. Step 4: extract into a scratch folder,
# run from a scratch cwd that holds EntityNames.csv. Step 5: compare with data-extracted/.
set -u
S="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/eC-dry"
SRC="D:/development/repo/alundra-casaengine-project-converter/alundra-datas-analyser"
GAME="D:/development/repo/Alundra Remake/Alundra (France)/Alundra (France)_extracted"
OUT="$S/extract-new"
LOG="$S/dry-run.log"
: > "$LOG"
say() { echo "[$(date +%H:%M:%S)] $*" | tee -a "$LOG"; }

say "step 1: git archive HEAD ($(git -C "$SRC" rev-parse --short HEAD))"
rm -rf "$S/dry"
mkdir -p "$S/dry/src"
git -C "$SRC" archive HEAD AlundraTools Directory.Build.props | tar -x -C "$S/dry/src"
say "archived: $(ls "$S/dry/src")"

say "step 2: rename in the scratch copy"
F="$S/dry/src/AlundraTools/AlundraDataExtractor/TiledMapExporter.cs"
grep -n 'Info\.C)' "$F" | tee -a "$LOG"
sed -i 's/TiledProperty.Int("C", gameMap.Info.C)/TiledProperty.Int("DustEffectId", gameMap.Info.C)/' "$F"
grep -n 'DustEffectId' "$F" | tee -a "$LOG"
say "exporter diff vs HEAD blob (line endings normalised):"
git -C "$SRC" show HEAD:AlundraTools/AlundraDataExtractor/TiledMapExporter.cs > "$S/TiledMapExporter.head.cs"
diff <(tr -d '\r' < "$S/TiledMapExporter.head.cs") <(tr -d '\r' < "$F") | tee -a "$LOG"
python -I "$S/edit_doc.py" "$S/dry/src/AlundraTools/docs/datas-bin-structure.md" "$S/doc_head_blob.md" | tee -a "$LOG"

say "step 3: build Release (in the copy)"
dotnet build "$S/dry/src/AlundraTools/AlundraDataExtractor/AlundraDataExtractor.csproj" -c Release -nologo -v q >> "$LOG" 2>&1
say "build exit: $?"

say "step 4: extract (cwd = scratch run folder with EntityNames.csv)"
rm -rf "$OUT" "$S/run"
mkdir -p "$OUT" "$S/run"
cp "$S/dry/src/AlundraTools/AlundraTools/EntityNames.csv" "$S/run/EntityNames.csv"
cd "$S/run" || exit 1
START=$(date +%s)
dotnet "$S/dry/src/AlundraTools/AlundraDataExtractor/bin/Release/net9.0-windows/AlundraDataExtractor.dll" "$GAME" "$OUT" > "$S/extract-stdout.log" 2>&1
say "extract exit: $? after $(( $(date +%s) - START )) s"
say "files: $(find "$OUT" -type f | wc -l)"

say "step 5: diff -rq against data-extracted"
cd "D:/development/repo/alundra-casaengine-project-converter" || exit 1
diff -rq "$OUT" data-extracted > "$S/diff-new-vs-dataextracted.txt" 2>&1
say "diff lines: $(wc -l < "$S/diff-new-vs-dataextracted.txt")"
say "done"
