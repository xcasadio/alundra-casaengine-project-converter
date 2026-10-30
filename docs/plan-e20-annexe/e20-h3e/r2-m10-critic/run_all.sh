#!/bin/bash
# run_all.sh OUTDIR [PARALLEL] : EVERY key of the h3e-r2-m10 measurement, from the bench copy (python -B), one file per key ; two executions must give the same MANIFEST.md5
S="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m10-critic"
mkdir -p "$1"; OUT="$(cd "$1" && pwd)"; N=${2:-10}; cd "$S/bench"
J="$OUT/.jobs"; : > "$J"
dep() { n="$1"; shift; echo "python -B m10_dep.py $* tsv=$OUT/dep_$n.tsv > $OUT/dep_$n.txt 2>&1" >> "$J"; }
# --- the natural departures (no walk): east y=440 (the bomb thrown to the east), rebounds, north x=252 (thrown to the north)
for x in 150 153 156 161 163 164 165 168 176 180; do dep east_$x $x 440 right; done
for x in 190 194 198 202; do dep reb_$x $x 440 right; done
for y in 468 492 498; do dep north_$y 252 $y up; done
# --- the walk variants: wa = walk away (Left / Down 40 ticks from tick 60) ; wb = walk away then back (Right / Up 45 ticks from K+80 = tick 326, or 322 for the K+21 class)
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
# --- the same departures with the 22 map events and the flags OFF (the events/flags must not change one number)
for x in 156 164; do dep off_east_$x $x 440 right events=0 flags=; done
dep off_north_468 252 468 up events=0 flags=
dep off_north_492 252 492 up events=0 flags=
dep off_reb_198 198 440 right events=0 flags=
# --- counterfactual probes for the mutation predictions of the plan (harness pokes, documented in m10_dep.py): ParentEntity of the child not set ; the bomb nibble no longer matching
dep mutP_east_156 156 440 right parent0=1
dep mutP_east_164 164 440 right parent0=1
dep mutN_east_156 156 440 right nibble=5
dep mutN_east_164 164 440 right nibble=5
# --- (c) the gift of B[8]
echo "python -B m10_gift.py 0 215,712 6 > $OUT/gift_bag0_G215_G712.txt 2>&1" >> "$J"
echo "python -B m10_gift.py 1 215,712 6 > $OUT/gift_bag1_G215_G712.txt 2>&1" >> "$J"
echo "python -B m10_gift.py 0 215 6 > $OUT/gift_bag0_G215_only.txt 2>&1" >> "$J"
echo "python -B m10_gift.py 0 712 6 > $OUT/gift_bag0_G712_only.txt 2>&1" >> "$J"
echo "python -B m10_gift.py 0 215,712,714 6 > $OUT/gift_bag0_G215_G712_G714.txt 2>&1" >> "$J"
echo "python -B m10_gift.py 0 - 6 > $OUT/gift_bag0_noflag.txt 2>&1" >> "$J"
# --- (a) the sword
echo "python -B m10_sword.py 252 480 up sq=4 tmax=30 > $OUT/sword_north_252_480.txt 2>&1" >> "$J"
echo "python -B m10_sword.py 195 440 right sq=4 tmax=30 > $OUT/sword_east_195_440.txt 2>&1" >> "$J"
# --- (b) the reload
echo "python -B m10_reload.py reload > $OUT/reload_reload.txt 2>&1" >> "$J"
echo "python -B m10_reload.py noreload > $OUT/reload_noreload.txt 2>&1" >> "$J"
xargs -P "$N" -I{} bash -c "{}" < "$J"
rm -f "$J"
( cd "$OUT" && md5sum * | sort -k2 > MANIFEST.md5 )
echo done "$OUT" "$(ls "$OUT" | wc -l)" files
