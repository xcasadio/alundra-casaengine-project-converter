#!/bin/bash
# run_nopress.sh OUTDIR : the east departures x = 150..170 WITHOUT the 3-tick press (Alundra faces east and stays still: "sans avancer"), tail 30
S="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m10-critic"
mkdir -p "$1"; OUT="$(cd "$1" && pwd)"; N=${2:-12}; cd "$S/bench"
J="$OUT/.jobs"; : > "$J"
for x in $(seq 150 170); do echo "python -B m10_dep.py $x 440 right press=0 tail=30 > $OUT/scan_east_$x.txt 2>&1" >> "$J"; done
xargs -P "$N" -I{} bash -c "{}" < "$J"; rm -f "$J"
( cd "$OUT" && md5sum * | sort -k2 > MANIFEST.md5 )
echo done "$OUT" "$(ls "$OUT" | wc -l)" files
