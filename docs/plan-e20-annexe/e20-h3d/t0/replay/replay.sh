#!/bin/bash
# replay.sh <run dir>: replays the vectors and keys of the E20.h3d T0 from a copy of the oracle (python -B -I through L.py).
# The copy holds L.py, run/ (e20-h3/bin/run + the 4 scripts of the reader), crun/ (e20-h3/critic/run + the 7 scripts of the critic), tools/ (e20-h3/bin/tools),
# oracle/ files of this annex are copied into crun/ by the caller (my_goldens_pot_extra.py, my_goldcheck_pot_extra.py).
R=$1
cd "$R" || exit 1
P="python -B -I L.py"
O=$R/out
# the vectors of the pot: regenerated from the real code, compared with the deposited file, replayed through the model from an empty memory
$P crun my_goldens_pot.py 25 20261027 > $O/goldens_pot_regen.txt 2>&1
$P crun my_goldcheck_pot.py > $O/goldens_pot_check.txt 2>&1
$P crun my_diff_pot.py 8000 > $O/diff_pot_8000.txt 2>&1
# the three new vectors (T0 (b), revision 1)
$P crun my_goldens_pot_extra.py > $O/goldens_pot_extra_regen.txt 2>&1
$P crun my_goldcheck_pot_extra.py > $O/goldens_pot_extra_check.txt 2>&1
# the keys of the great jump of the pot (the reader) and of the walking hero (the critic)
for m in wake control nowake early100 early117; do $P crun scen_potjump.py $m > $O/potjump_$m.txt 2>&1; done
$P crun my_potwalk.py 95 100 175 260 107 > $O/walk_a.txt 2>&1
$P crun my_potwalk.py 95 100 135 200 107 > $O/walk_early135.txt 2>&1
$P crun my_beans_pot_replay.py > $O/beans_pot_replay.txt 2>&1
$P crun my_potwalk_nowake.py 95 100 175 260 107 > $O/walk_nowake.txt 2>&1
# the sequence of the preset on the REAL cells of the map 144 (for the recipe only, the oracle of no test): the beans thrown at the pot from the tile (11, 17), the climb, the hold, the great jump north (three lengths of the held direction), and the control from the dormant pot
$P run h3d_m144.py 100 106 170 25 260 > $O/m144_wake_hold25.txt 2>&1
$P run h3d_m144.py 100 106 170 15 260 > $O/m144_wake_hold15.txt 2>&1
$P run h3d_m144.py 100 106 170 0 260 > $O/m144_wake_hold0.txt 2>&1
$P run h3d_m144.py 100 106 170 25 260 nowake > $O/m144_nowake_hold25.txt 2>&1
# the generators print the absolute path of the copy: strip it, so that two copies give the same file
sed -i -E 's#-> .*[\/]out[\/]#-> out/#' $O/goldens_pot_regen.txt $O/goldens_pot_extra_regen.txt
echo done
