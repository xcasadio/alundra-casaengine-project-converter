#!/bin/bash
# replay.sh - E20.h3e2 T0a (a): the commands as they were run (from a COPY of the annexes in the scratchpad of the session; the copy carries the absolute paths below).
# 1. the copy of the annexes and the seeded bench (D-H3E0B-2, R-EL-1): patch_spell.py on every spellworld.py of the copy (12 files), the same script as h3e0b/t0/scripts/patch_spell.py.
S=/c/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/h3e2-t0
A=D:/development/repo/alundra-casaengine-project-converter/docs/plan-e20-annexe
mkdir -p $S/cp
for d in e20-h3 e20-h3b e20-h3c e20-h3d e20-h3e e20-h3cd-disc e20-a362-disc; do cp -r $A/$d $S/cp/$d; done
( cd $S/cp; for f in $(find . -name spellworld.py); do python -B $A/e20-h3e/h3e0b/t0/scripts/patch_spell.py $f; done )   # 12 files
# 2. the only other change: the leading path of the runners (S, C) and of my_maps.py, put back to the copy; the file EventOpcodeSizeTable.cs is the one of the HEAD of departure (copied to $S/cp/head/).
mkdir -p $S/cp/head; cp D:/development/repo/alundra-casaengine-project-converter/Alundra/Events/EventOpcodeSizeTable.cs $S/cp/head/
OLD="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next"
NEW="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/h3e2-t0/cp"
cd $S/cp/e20-h3e
sed -i "s#$OLD/h3e-r2-m14-critic#$NEW/e20-h3e/r2-m14-critic#g; s#$OLD/h3e-r2-m14/head#$NEW/head#g; s#$OLD/h3e/head#$NEW/head#g; s#$OLD/h3e-r2-m14#$NEW/e20-h3e/r2-m14#g" r2-m14/run_all.sh r2-m14-critic/run_critic.sh r2-m14-critic/run_loot.sh r2-m14/bench/my_maps.py r2-m14-critic/bench/my_maps.py r2-m14/h3critic/run/my_maps.py r2-m14-critic/h3critic/run/my_maps.py
# 3. the runs, all in the foreground
( cd r2-m14 && bash run_all.sh $S/runA/m14 )             # run A (120 files + MANIFEST.md5)
( cd r2-m14 && bash run_all.sh $S/runB/m14 )             # run B
( cd r2-m14-critic && bash run_critic.sh A )             # 38 outputs
( cd r2-m14-critic && bash run_critic.sh B )
( cd r2-m14-critic && bash run_loot.sh C )
B=$S/cp/e20-h3e/r2-m14/bench
( cd $B && python -B $S/cp/e20-h3e/r2-main/arc_rock_combined.py $B > $S/arcA.txt; python -B $S/cp/e20-h3e/r2-main/arc_rock_combined.py $B > $S/arcB.txt )
( cd $B && python -B r2_bean.py --hero 540 472 --bean 540 552 --bomb 520 552 --quiet > $S/w20A.txt; python -B r2_bean.py --hero 540 472 --bean 540 552 --bomb 520 552 --quiet > $S/w20B.txt; python -B r2_bean.py --hero 540 472 --bean 540 552 --bomb 540 568 --quiet > $S/s16A.txt )
