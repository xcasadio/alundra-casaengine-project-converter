#!/bin/bash
# make.sh: a scratch copy of the bench of the rock, seeded by R-EL-1 (the slot index at +0 and -1 at +0x48, as the map load 0x8003B24C writes them), and every natural and walk departure run with it.
R="D:/development/repo/alundra-casaengine-project-converter/docs/plan-e20-annexe/e20-h3e/r2-m10"
S="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/h3e0/seed"
rm -rf "$S/r2-m10" "$S/out"
mkdir -p "$S/r2-m10" "$S/out"
cp -r "$R/bench" "$R/h3critic" "$S/r2-m10/"
cd "$S/r2-m10/bench"
python "$S/patch_seed.py" m10lib.py
OUT="$S/out"
J="$OUT/.jobs"
: > "$J"
dep() { n="$1"; shift; echo "python -B m10_dep.py $* tsv=$OUT/dep_$n.tsv > $OUT/dep_$n.txt 2>&1" >> "$J"; }
for x in 150 153 156 161 163 164 165 168 176 180; do dep east_$x $x 440 right; done
for x in 190 194 198 202; do dep reb_$x $x 440 right; done
for y in 468 492 498; do dep north_$y 252 $y up; done
dep wa_east_156 156 440 right walk=60:left:40
dep wa_east_161 161 440 right walk=60:left:40
dep wa_east_163 163 440 right walk=60:left:40
dep wa_east_176 176 440 right walk=60:left:40
dep wa_east_180 180 440 right walk=60:left:40
dep wa_north_492 252 492 up walk=60:down:40
dep wa_north_498 252 498 up walk=60:down:40
dep wb_east_156 156 440 right walk=60:left:40 walk=326:right:45 tail=200
dep wb_east_163 163 440 right walk=60:left:40 walk=322:right:45 tail=200
dep wb_north_492 252 492 up walk=60:down:40 walk=326:up:45 tail=200
xargs -P 8 -I{} bash -c "{}" < "$J"
echo done
