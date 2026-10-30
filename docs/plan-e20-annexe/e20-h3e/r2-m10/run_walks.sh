#!/bin/bash
# run_walks.sh OUTDIR : the walk variants (walk away after the throw so that the child is NOT picked up in flight, walk back to pick it up on the ground)
S="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m10"
mkdir -p "$1"; OUT="$(cd "$1" && pwd)"; cd "$S/bench"
run() { n="$1"; shift; python -B m10_dep.py "$@" tsv="$OUT/dep_$n.tsv" > "$OUT/dep_$n.txt" 2>&1; }
run wa_east_156 156 440 right walk=60:left:40 &
run wa_east_161 161 440 right walk=60:left:40 &
run wa_east_163 163 440 right walk=60:left:40 &
run wa_north_492 252 492 up walk=60:down:40 &
run wa_north_498 252 498 up walk=60:down:40 &
run wb_east_156 156 440 right walk=60:left:40 walk=326:right:45 tail=200 &
run wb_east_163 163 440 right walk=60:left:40 walk=322:right:45 tail=200 &
run wb_north_492 252 492 up walk=60:down:40 walk=326:up:45 tail=200 &
run wh_east_180 180 440 right walk=60:left:40 &
run wh_east_176 176 440 right walk=60:left:40 &
wait
( cd "$OUT" && md5sum dep_* | sort -k2 > MANIFEST.md5 )
echo done "$OUT"
