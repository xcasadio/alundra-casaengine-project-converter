#!/usr/bin/env bash
# T0.2 of ai-agent/tasks/project-generator-tasks.md: two full, independent runs of the old chain (extractor, then
# converter), each into new empty folders, with absolute paths, run as built executables (no launch profile applies).
# Usage: bash run_old_chain.sh <worktree> <work-dir> <run-name>...
# Each run-name N gives <work-dir>/data-extracted-N and <work-dir>/project-N, and durations in <work-dir>/durations.tsv.
set -euo pipefail
WT="$1"; WORK="$2"; shift 2
INPUT="D:/development/repo/Alundra Remake/Alundra (France)/Alundra (France)_extracted"
EXTRACTOR_DIR="$WT/alundra-datas-analyser/AlundraTools/AlundraDataExtractor/bin/Release/net9.0-windows"
EXTRACTOR="$EXTRACTOR_DIR/AlundraDataExtractor.exe"
CONVERTER="$WT/alundra-casaengine-project-converter/bin/Debug/net9.0-windows/alundra-casaengine-project-converter.exe"

# The extractor reads EntityNames.csv from the working directory or its own folder
# (AlundraEngine/EntityNames.cs:19-21); the tracked copy is put beside the executable.
cp "$WT/alundra-datas-analyser/AlundraTools/AlundraTools/EntityNames.csv" "$EXTRACTOR_DIR/EntityNames.csv"

mkdir -p "$WORK"
for name in "$@"; do
  extracted="$WORK/data-extracted-$name"
  project="$WORK/project-$name"
  for dir in "$extracted" "$project"; do
    if [ -e "$dir" ]; then echo "refusing to reuse existing $dir" >&2; exit 1; fi
    mkdir "$dir"
  done
  start=$(date +%s%N)
  (cd "$EXTRACTOR_DIR" && "$EXTRACTOR" "$INPUT" "$extracted") > "$WORK/extract-$name.log" 2>&1
  mid=$(date +%s%N)
  (cd "$(dirname "$CONVERTER")" && "$CONVERTER" "$extracted" "$project") > "$WORK/convert-$name.log" 2>&1
  end=$(date +%s%N)
  printf '%s\textract_ms\t%d\n%s\tconvert_ms\t%d\n' "$name" $(( (mid - start) / 1000000 )) "$name" $(( (end - mid) / 1000000 )) >> "$WORK/durations.tsv"
  echo "run $name done"
done
