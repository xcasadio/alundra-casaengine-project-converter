#!/bin/bash
# THROWAWAY measure: BombAi and BeansAi without their JoinsBirthTick = false (the interface's marker stays true): which tests move. The two files are restored at the end.
S=/c/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad
SW=C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad
SK=$SW/e20e0a3b-exec/skipcopy.targets
R=/d/development/repo/alundra-casaengine-project-converter
OUT=$S/h3e0/seed/dll
mkdir -p $OUT
sed -i '/bomb\.JoinsBirthTick = false;/d' $R/Alundra/Ai/Items/BombAi.cs
sed -i '/bean\.JoinsBirthTick = false;/d' $R/Alundra/Ai/Items/BeansAi.cs
git -C "$R" diff --stat -- Alundra/Ai/Items > $OUT/diff.txt
cd $R/Alundra.Tests
dotnet build -c Release -p:CustomAfterMicrosoftCommonTargets=$SK -v q --nologo > $OUT/build.txt 2>&1
tail -3 $OUT/build.txt
N=Alundra.Tests
for p in 1 2 3 4 5 6 7; do
  F=$(sed -n "/^  $p) F=/p" $R/docs/plan-e20-annexe/e20-h3e/h3e0/t2/suite/part.sh | sed -E 's/^  [0-9]\) F="//; s/";;$//; s/\$N/Alundra.Tests/g')
  dotnet test -c Release --no-build -p:CustomAfterMicrosoftCommonTargets=$SK --filter "$F" --blame-hang-timeout 60s > $OUT/part$p.txt 2>&1 &
done
wait
for p in 1 2 3 4 5 6 7; do echo "part$p $(tail -1 $OUT/part$p.txt | cut -c1-120)"; done
grep -h "\[FAIL\]" $OUT/part*.txt | sed -E 's/^ *//' | sort -u > $OUT/failed.txt
wc -l $OUT/failed.txt
git -C "$R" restore -- Alundra/Ai/Items/BombAi.cs Alundra/Ai/Items/BeansAi.cs
git -C "$R" restore -- docs/hero-trace-389-highground-fixedstep.txt docs/hero-trace-389-highground-freestep.txt docs/hero-trace-389-spawn-fixedstep.txt docs/hero-trace-389-spawn-freestep.txt
git -C "$R" status --short > $OUT/status.txt
echo finished
