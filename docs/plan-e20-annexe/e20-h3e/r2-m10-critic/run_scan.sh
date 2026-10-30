#!/bin/bash
# run_scan.sh OUTDIR : the east departures x = 150..210 (and the north y = 460..512 step 2), tail 30 ticks after K only: the table "opening tick / hurt tick / rest of the bomb as a function of the departure"
S="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m10-critic"
mkdir -p "$1"; OUT="$(cd "$1" && pwd)"; N=${2:-12}; cd "$S/bench"
J="$OUT/.jobs"; : > "$J"
for x in $(seq 150 210); do echo "python -B m10_dep.py $x 440 right tail=30 > $OUT/scan_east_$x.txt 2>&1" >> "$J"; done
for y in $(seq 460 2 512); do echo "python -B m10_dep.py 252 $y up tail=30 > $OUT/scan_north_$y.txt 2>&1" >> "$J"; done
xargs -P "$N" -I{} bash -c "{}" < "$J"; rm -f "$J"
( cd "$OUT" && md5sum * | sort -k2 > MANIFEST.md5 )
echo done "$OUT" "$(ls "$OUT" | wc -l)" files
