#!/bin/bash
# run_deps.sh OUTDIR : the integrated key of every departure of the list, one process per departure (python -B), summary in OUTDIR/dep_<name>.txt, per-tick table in OUTDIR/dep_<name>.tsv
S="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m10"
mkdir -p "$1"; OUT="$(cd "$1" && pwd)"; cd "$S/bench"
run() { n="$1"; shift; python -B m10_dep.py "$@" tsv="$OUT/dep_$n.tsv" > "$OUT/dep_$n.txt" 2>&1; }
jobs_list=(
 "east_156 156 440 right" "east_161 161 440 right" "east_163 163 440 right" "east_164 164 440 right" "east_165 165 440 right" "east_168 168 440 right"
 "east_176 176 440 right" "east_180 180 440 right"
 "reb_190 190 440 right" "reb_194 194 440 right" "reb_198 198 440 right" "reb_202 202 440 right"
 "north_468 252 468 up" "north_492 252 492 up" "north_498 252 498 up"
)
N=${2:-6}
i=0
for j in "${jobs_list[@]}"; do
  set -- $j
  run "$@" &
  i=$((i+1))
  if (( i % N == 0 )); then wait; fi
done
wait
( cd "$OUT" && md5sum dep_* | sort -k2 > MANIFEST.md5 )
echo done "$OUT"
