#!/bin/bash
# run_all.sh OUTDIR : every key of the h3e round 2 on the map 14, from the bench copy (python -B).  Two executions give the same files (cmp / diff -rq).
S="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m14-critic"
OUT="$1"; mkdir -p "$OUT"; cd "$S/bench"
python -B drive_bean.py "$OUT/bean" &
python -B drive_grass.py "$OUT/grass" &
python -B drive_rock.py "$OUT/rock" &
python -B scan_bean_tiers.py "$OUT/bean_tiers.txt" > /dev/null &
python -B drive_bean_alt.py "$OUT/bean_alt" &
python -B drive_final_uninit.py "$OUT/uninit_final.txt" > /dev/null &
python -B r2_rock_births.py > "$OUT/rock_births_and_cuts.txt" 2>&1 &
python -B rock_child_path.py > "$OUT/rock_child_path_per_tick.txt" 2>&1 &
python -B check_uninit.py > "$OUT/uninit_reads_check.txt" 2>&1 &
python -B r2_lid_arcs.py "$OUT/lid_arcs.txt" > /dev/null &
python -B r2_lid_zone.py "$OUT/lid_zone.txt" > /dev/null &
python -B lootcheck.py create > "$OUT/loot_create.txt" 2>&1 &
python -B lootcheck.py death > "$OUT/loot_death.txt" 2>&1 &
python -B lootcheck.py indep > "$OUT/loot_indep.txt" 2>&1 &
python -B loot_sequence.py > "$OUT/loot_sequence.txt" 2>&1 &
python -B r2_bean.py --hero 540 472 --bean 540 552 --bomb 540 552 --seed-before-bean 0x35E36190 > "$OUT/bean_main_dllcontent.txt" 2>&1 &
wait
python -B lootmodel.py table > "$OUT/loot_table_model.txt" 2>&1
for h in "540 472" "540 632" "660 552" "420 552" "420 472" "660 472" "756 696" "780 696" "300 408" "339 408" "293 408"; do echo -n "hero $h : "; python -B r2_others.py --hero $h --ticks 60 --only 79 --all | tail -1 | sed 's/.*Beannoids no longer dormant/no longer dormant/' | cut -c1-120; done > "$OUT/others_dormancy_by_hero.txt" 2>&1
for h in "756 696" "780 696" "540 472"; do python -B r2_others.py --hero $h --ticks 200; done > "$OUT/others_draws_all_placements.txt" 2>&1
for ty in 79 199 136 144 153 30 25 254 238 252; do echo "--- only type idx $ty"; python -B r2_others.py --hero 540 472 --ticks 300 --only $ty --all | tail -1 | cut -c1-260; done > "$OUT/others_draws_by_type.txt" 2>&1
( cd "$OUT" && find . -type f ! -name MANIFEST.md5 | sort | xargs md5sum > MANIFEST.md5 )
echo done "$OUT"
