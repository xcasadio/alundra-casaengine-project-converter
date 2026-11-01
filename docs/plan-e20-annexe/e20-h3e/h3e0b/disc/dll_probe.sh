#!/bin/bash
# THROWAWAY measure: the DLL without the two JoinsBirthTick = false, replayed by the probes of h3e1 T0 against the keys of the seeded bench.
S=/c/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad
SW=C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad
SK=$SW/e20e0a3b-exec/skipcopy.targets
R=/d/development/repo/alundra-casaengine-project-converter
A=$R/docs/plan-e20-annexe/e20-h3e/h3e1/t0/probes
OUT=$S/h3e0/seed/probe
mkdir -p $OUT/probes
sed -i '/bomb\.JoinsBirthTick = false;/d' $R/Alundra/Ai/Items/BombAi.cs
sed -i '/bean\.JoinsBirthTick = false;/d' $R/Alundra/Ai/Items/BeansAi.cs
cp $A/H3e1T0ProbeTests.cs.txt $R/Alundra.Tests/Arcs/H3e1T0ProbeTests.cs
cd $R/Alundra.Tests
dotnet build -c Release -p:CustomAfterMicrosoftCommonTargets=$SK -v q --nologo > $OUT/build.txt 2>&1
tail -3 $OUT/build.txt
H3E1_OUT=$SW/h3e0/seed/probe/probes dotnet test -c Release --no-build -p:CustomAfterMicrosoftCommonTargets=$SK --filter FullyQualifiedName~H3e1T0ProbeTests --blame-hang-timeout 60s > $OUT/probes.txt 2>&1
tail -1 $OUT/probes.txt
rm $R/Alundra.Tests/Arcs/H3e1T0ProbeTests.cs
git -C "$R" restore -- Alundra/Ai/Items/BombAi.cs Alundra/Ai/Items/BeansAi.cs
git -C "$R" restore -- docs/hero-trace-389-highground-fixedstep.txt docs/hero-trace-389-highground-freestep.txt docs/hero-trace-389-spawn-fixedstep.txt docs/hero-trace-389-spawn-freestep.txt
cat $R/docs/plan-e20-annexe/e20-h3e/h3e0/disc/exp.sh | grep -n 'cmp_dll_key' | sed -E 's/^[0-9]+://' > $OUT/cmpline.txt
git -C "$R" status --short > $OUT/status.txt
echo finished
