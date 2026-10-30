#!/bin/bash
C="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e-r2-m14-critic"
T="$1"; O="$C/out"; cd "$C/bench"
python -B lootcheck.py create > "$O/loot_create_$T.txt" 2>&1 &
python -B lootcheck.py death > "$O/loot_death_$T.txt" 2>&1 &
python -B lootcheck.py indep > "$O/loot_indep_$T.txt" 2>&1 &
python -B loot_sequence.py > "$O/loot_sequence_$T.txt" 2>&1 &
wait
python -B lootmodel.py table > "$O/loot_table_model_$T.txt" 2>&1
echo done loot $T
