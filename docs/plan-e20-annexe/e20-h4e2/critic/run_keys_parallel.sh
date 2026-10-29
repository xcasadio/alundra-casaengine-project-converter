#!/bin/bash
# usage: run_keys_parallel.sh OUT NGROUPS
C="C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-next/h4e2-critic"
OUT="$1"; N="$2"
mkdir -p "$OUT" "$C/logs"
cd "$C/his/h4o"
for g in $(seq 0 $((N-1))); do
  names=$(awk -v g=$g -v n=$N '(NR-1)%n==g{printf "%s ", $1}' "$C/names.txt")
  python -B wind2_make_keys.py "$OUT" --only $names > "$C/logs/$(basename $OUT)_g$g.log" 2>&1 &
done
wait
echo done
