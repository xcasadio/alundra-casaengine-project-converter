#!/bin/bash
# run_extra.sh OUTDIR : the keys added after run_all.sh (the child of the rock, the throw against the rock).  Two executions must give the same manifest.
S="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e"
OUT="$1"; mkdir -p "$OUT"; cd "$S/bench"
( for h in "200 440" "300 440" "252 500" "252 400" "252 456"; do set -- $h; python -B k_child.py 10 $1 $2 > "$OUT/child_m10_hero_$1_$2.txt" 2>&1; done
  for h in "180 408" "280 408" "228 470"; do set -- $h; python -B k_child.py 14 $1 $2 > "$OUT/child_m14_hero_$1_$2.txt" 2>&1; done ) &
( for x in $(seq 150 4 206); do python -B k_rock_throw.py 10 $x 440 quiet 2>&1 | tail -1; done > "$OUT/rock_throw_m10_east_scan.txt" 2>&1 ) &
( for y in $(seq 456 6 500); do python -B k_rock_throw.py 10 252 $y quiet up 2>&1 | tail -1; done > "$OUT/rock_throw_m10_north_scan.txt" 2>&1 ) &
( python -B k_rock_throw.py 10 150 440 > "$OUT/rock_throw_m10_hero150_full.txt" 2>&1; python -B k_rock_throw.py 10 170 440 > "$OUT/rock_throw_m10_hero170_full.txt" 2>&1 ) &
wait
( cd "$OUT" && md5sum * | sort -k2 > MANIFEST.md5 )
echo done "$OUT"
