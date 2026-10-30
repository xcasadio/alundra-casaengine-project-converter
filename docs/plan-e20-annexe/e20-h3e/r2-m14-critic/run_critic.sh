#!/bin/bash
# run_critic.sh TAG : every key of the report replayed from the critic bench copy, names identical to the report's out/ (suffix _TAG). python -B.
C="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m14-critic"
T="$1"; O="$C/out"; mkdir -p "$O"; cd "$C/bench"
python -B drive_bean.py "$O/bean_$T" > /dev/null &
python -B drive_grass.py "$O/grass_$T" > /dev/null &
python -B drive_rock.py "$O/rock_$T" > /dev/null &
python -B scan_bean_tiers.py "$O/bean_tiers_$T.txt" > /dev/null &
python -B drive_bean_alt.py "$O/bean_alt_$T" > /dev/null &
python -B r2_rock_births.py > "$O/rock_births_and_cuts_$T.txt" 2>&1 &
python -B rock_child_path.py > "$O/rock_child_path_per_tick_$T.txt" 2>&1 &
python -B check_uninit.py > "$O/uninit_reads_check_$T.txt" 2>&1 &
python -B r2_lid_arcs.py "$O/lid_arcs_$T.txt" > /dev/null &
python -B r2_lid_zone.py "$O/lid_zone_$T.txt" > /dev/null &
python -B lootcheck.py create > "$O/loot_create_$T.txt" 2>&1 &
python -B lootcheck.py death > "$O/loot_death_$T.txt" 2>&1 &
python -B lootcheck.py indep > "$O/loot_indep_$T.txt" 2>&1 &
python -B loot_sequence.py > "$O/loot_sequence_$T.txt" 2>&1 &
python -B r2_bean.py --hero 540 472 --bean 540 552 --bomb 540 552 --seed-before-bean 0x35E36190 > "$O/bean_main_dllcontent_$T.txt" 2>&1 &
wait
python -B lootmodel.py table > "$O/loot_table_model_$T.txt" 2>&1
for h in "540 472" "540 632" "660 552" "420 552" "420 472" "660 472" "756 696" "780 696" "300 408" "339 408" "293 408"; do echo -n "hero $h : "; python -B r2_others.py --hero $h --ticks 60 --only 79 --all | tail -1 | sed 's/.*Beannoids no longer dormant/no longer dormant/' | cut -c1-120; done > "$O/others_dormancy_by_hero_$T.txt" 2>&1
for h in "756 696" "780 696" "540 472"; do python -B r2_others.py --hero $h --ticks 200; done > "$O/others_draws_all_placements_$T.txt" 2>&1
for ty in 79 199 136 144 153 30 25 254 238 252; do echo "--- only type idx $ty"; python -B r2_others.py --hero 540 472 --ticks 300 --only $ty --all | tail -1 | cut -c1-260; done > "$O/others_draws_by_type_$T.txt" 2>&1
echo done $T
