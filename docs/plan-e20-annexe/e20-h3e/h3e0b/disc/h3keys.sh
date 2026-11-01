#!/bin/bash
# THROWAWAY measure: a few keys of h3b and h3c on the bench seeded in spellworld.make, the critic's oracle and the reading's. usage: h3keys.sh
S="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/h3e0/seed"
R="D:/development/repo/alundra-casaengine-project-converter/docs/plan-e20-annexe"
rm -rf "$S/h3k"
mkdir -p "$S/h3k/seeded" "$S/h3k/plain"
for V in seeded plain; do
  W="$S/h3k/$V"
  cp -r "$R/e20-h3/critic/run" "$W/crun"
  cp -r "$R/e20-h3/bin/run" "$W/brun"
  mkdir -p "$W/results"
  cp "$R"/e20-a362-disc/critic/src/k_*.py "$W/crun/" 2>/dev/null
  cp "$R/e20-a362-disc/critic/run/runpy.py" "$W/crun/" 2>/dev/null
  cp "$R"/e20-h3b/scripts/*.py "$W/crun/"
  if [ "$V" = seeded ]; then
    python "$S/patch_spell.py" "$W/crun/spellworld.py"
    python "$S/patch_spell.py" "$W/brun/spellworld.py"
  fi
done
run() { # variant dir script args out
  V=$1; D=$2; shift 2; O=$1; shift
  ( cd "$S/h3k/$V/$D" && PYTHONIOENCODING=utf-8 python -B "$@" > "$S/h3k/$V/$O.txt" 2>&1 )
}
for V in seeded plain; do
  run $V crun bomb_timeline scen_bomb1.py &
  run $V crun hurt_circle scen_hurt_circle.py &
  run $V crun k_w8 k_w8_explode_in_hands.py &
  run $V crun k_throw k_throw_explode.py &
  run $V crun sparks pf_run.py k_h3b_sparks.py &
  run $V brun beans_basic sc_beans.py basic &
  run $V brun bomb_hurt sc_hurt.py 222 &
  run $V brun bomb_limit3 sc_misc.py limit3 &
  wait
done
for f in bomb_timeline hurt_circle k_w8 k_throw sparks beans_basic bomb_hurt bomb_limit3; do
  echo "=== $f: plain $(wc -l < "$S/h3k/plain/$f.txt") lines, seeded $(wc -l < "$S/h3k/seeded/$f.txt") lines, differing $(diff "$S/h3k/plain/$f.txt" "$S/h3k/seeded/$f.txt" | grep -c '^[<>]')"
done
echo finished
