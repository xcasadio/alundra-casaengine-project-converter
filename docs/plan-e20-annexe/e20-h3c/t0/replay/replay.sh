#!/bin/bash
# replay.sh <run dir>: replays the vectors and keys of the E20.h3c T0 from a copy of the oracle (python -B -I through L.py).
R=$1
cd "$R" || exit 1
P="python -B -I L.py"
O=$R/out
# keys of h3 (beans) from the harness of the reading
for n in basic hurt water carry_long; do $P run sc_beans.py $n > $O/beans_$n.txt 2>&1; done
$P run sc_throw.py 0x1F > $O/beans_throw_4dirs.txt 2>&1
# keys of the critic of h3
$P crun scen_beans.py > $O/beans_nopot.txt 2>&1
$P crun my_beans_pot_replay.py > $O/beans_pot.txt 2>&1
$P crun scen_cancels.py death 0x1f 60 > $O/cancels_beans_death.txt 2>&1
# new keys (revision 1): lock20 and exitcell with the item 0x1F, and the beans thrown into deep water
$P crun scen_cancels.py lock20 0x1f 60 > $O/cancels_beans_lock20.txt 2>&1
$P crun scen_cancels.py exitcell 0x1f 60 > $O/cancels_beans_exitcell.txt 2>&1
$P crun scen_water.py > $O/water_thrown_bomb_and_beans.txt 2>&1
# vectors: goldens of the critic (regenerated from the real code, then replayed through the models), random vectors
cp results/goldens_critic.json results/goldens_critic.orig.json
$P crun my_goldens.py 25 20261018 > $O/goldens_regen.txt 2>&1
cmp results/goldens_critic.json results/goldens_critic.orig.json > $O/goldens_cmp.txt 2>&1 && echo "goldens_critic.json regenerated: identical" >> $O/goldens_cmp.txt
$P crun my_goldcheck2.py > $O/goldens_check.txt 2>&1
$P crun my_diff.py 6000 20261027 start_beans drv_beans cancel_beans C73 E21 > $O/diff_beans_6000.txt 2>&1
$P run h3_vec.py 3000 100 start_beans drv_beans cancel_beans C73 E21 > $O/diff_h3vec_3000.txt 2>&1
sed -i -E "s/  \([0-9.]+s\)$//" $O/diff_beans_6000.txt
# P2 on the oracle (h3c_p2.py is placed in the run/ folder of each copy): the beans thrown north from the tiles (11, 16) and (11, 17) of the map 144, with and without the real pot
for r in 16 17; do $P run h3c_p2.py $r > $O/p2_row$r.txt 2>&1; $P run h3c_p2.py $r nopot > $O/p2_row${r}_nopot.txt 2>&1; done
echo done
