#!/bin/bash
# run_all.sh OUTDIR : every key and check of the h3e reading, from the bench copy ($S/bench), python -B.  Two executions (run A, run B) must give the same manifest.
S="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h3e"
OUT="$1"; mkdir -p "$OUT"; cd "$S/bench"
( python -B k_rock95.py one 10 252 440 > "$OUT/rock95_m10_one_center.txt" 2>&1; python -B k_rock95.py one 14 228 408 > "$OUT/rock95_m14_one_center.txt" 2>&1; python -B k_rock95.py grid 10 > "$OUT/rock95_m10_grid.txt" 2>&1 ) &
( python -B k_rock95.py grid 14 > "$OUT/rock95_m14_grid.txt" 2>&1; python -B k_rock95.py edges 10 > "$OUT/rock95_m10_edges.txt" 2>&1 ) &
( python -B k_rock95.py axes 10 > "$OUT/rock95_m10_axes.txt" 2>&1; python -B k_rock95.py axes 14 > "$OUT/rock95_m14_axes.txt" 2>&1; python -B k_rock95.py edges 14 > "$OUT/rock95_m14_edges.txt" 2>&1 ) &
( python -B vec95.py 20000 95 > "$OUT/vec95_20000_s95.txt" 2>&1; python -B vec95.py 20000 96 > "$OUT/vec95_20000_s96.txt" 2>&1 ) &
( python -B vec95.py mut 20000 95 > "$OUT/vec95_mutants_s95.txt" 2>&1 ) &
( python -B k_bean_bomb.py > "$OUT/bean_bomb_centre.txt" 2>&1
  for a in "0 0" "33 22" "-33 22" "33 -22" "-33 -22" "34 0" "-34 0" "0 23" "0 -23" "0 22" "0 -22" "20 10"; do set -- $a; python -B k_bean_bomb.py --dx $1 --dy $2 --quiet > "$OUT/bean_bomb_dx$1_dy$2.txt" 2>&1; done
  for an in 0 1 3 4 7; do python -B k_bean_bomb.py --anim $an --quiet > "$OUT/bean_bomb_anim$an.txt" 2>&1; done
  python -B k_grass_loot.py > "$OUT/grass_loot_free.txt" 2>&1; python -B k_grass_loot.py full > "$OUT/grass_loot_full.txt" 2>&1
  python -B k_grass_loot.py 252 200 > "$OUT/grass_loot_free_again.txt" 2>&1
  python -B k_hop.py 100 0x200000 > "$OUT/hop_sprite100.txt" 2>&1; python -B k_hop.py 115 0x200000 > "$OUT/hop_sprite115.txt" 2>&1 ) &
( python -B k_throw_explode.py > "$OUT/replay_k_throw_explode.txt" 2>&1; python -B k_w8_explode_in_hands.py > "$OUT/replay_k_w8.txt" 2>&1; python -B sc_hurt.py 222 > "$OUT/replay_sc_hurt_222.txt" 2>&1; python -B sc_misc.py chain > "$OUT/replay_bomb_chain.txt" 2>&1; python -B sc_misc.py grass > "$OUT/replay_bomb_grass.txt" 2>&1 ) &
wait
for f in rock95_m10_grid rock95_m10_axes rock95_m10_edges; do python -B model_rock.py "$OUT/$f.txt" 10 > "$OUT/model_$f.txt" 2>&1; done
for f in rock95_m14_grid rock95_m14_axes rock95_m14_edges; do python -B model_rock.py "$OUT/$f.txt" 14 > "$OUT/model_$f.txt" 2>&1; done
( cd "$OUT" && md5sum * | sort -k2 > MANIFEST.md5 )
echo done "$OUT"
