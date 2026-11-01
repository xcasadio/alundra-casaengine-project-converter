#!/bin/bash
# run_h3b.sh RD OUT : every key of the table (b) of e20-h3b/README.md, plain and with the per-frame step, from the run dir RD (L.py, run/, crun/). Output files in OUT.
RD=$1; OUT=$2; mkdir -p "$OUT/pf"; cd "$RD" || exit 1
J="$OUT/.jobs"; : > "$J"
P="python -B -I L.py"
j() { # name dir script args...
  n=$1; d=$2; shift 2
  echo "$P $d $* > $OUT/$n.txt 2>&1" >> "$J"
  echo "$P $d pf_run.py $* > $OUT/pf/$n.txt 2>&1" >> "$J"
}
j bomb_timeline crun scen_bomb1.py
j scen_limit3 crun scen_limit3.py
j throw_dirs crun scen_throwdirs.py
j water crun scen_water.py
j hurt_circle crun scen_hurt_circle.py
j hero_hit crun scen_herohit.py
j k_w8_explode_in_hands crun k_w8_explode_in_hands.py
j k_throw_explode crun k_throw_explode.py
j k_limit3_hero crun k_limit3_hero.py
j hero_thresholds crun c_zone_hero.py
for s in wall wall2 locked air_throw water thrown_in_water limit3 fuse chain grass air_start carry_actions death; do j bomb_$s run sc_misc.py $s; done; j bomb_beans_relift run sc_misc.py relift
j bomb_throw_4dirs run sc_throw.py 0x23
j bomb_hurt_while_carrying_bomb run sc_hurt.py 222
# the sparks
echo "$P crun k_h3b_sparks.py > $OUT/spark_values_plain.txt 2>&1" >> "$J"
echo "$P crun pf_run.py k_h3b_sparks.py > $OUT/spark_values_pf.txt 2>&1" >> "$J"
xargs -P 12 -I{} bash -c "{}" < "$J"
rm -f "$J"
( cd "$OUT" && for f in spark_values_plain spark_values_pf; do :; done )
echo done "$OUT"
