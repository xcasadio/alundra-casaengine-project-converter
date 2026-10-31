#!/bin/bash
# THROWAWAY experiment of the discovery of E20.h3e0. usage: exp.sh A|B  (the tree is patched by patch.py and restored by the caller)
V=$1
S=/c/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad
SW=C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad
SK=$SW/e20e0a3b-exec/skipcopy.targets
R=/d/development/repo/alundra-casaengine-project-converter
A=$R/docs/plan-e20-annexe/e20-h3e/h3e1/t0/probes
K=$R/docs/plan-e20-annexe/e20-h3e/r2-m10/keys/A
OUT=$S/h3e0/out$V
mkdir -p $OUT/probes
python -B $S/h3e0/patch.py $V || exit 1
cp $A/H3e1T0ProbeTests.cs.txt $R/Alundra.Tests/Arcs/H3e1T0ProbeTests.cs
cd $R/Alundra.Tests
dotnet build -c Release -p:CustomAfterMicrosoftCommonTargets=$SK -v q --nologo > $OUT/build1.txt 2>&1
tail -3 $OUT/build1.txt
H3E1_OUT=$SW/h3e0/out$V/probes dotnet test -c Release --no-build -p:CustomAfterMicrosoftCommonTargets=$SK --filter FullyQualifiedName~H3e1T0ProbeTests --blame-hang-timeout 60s > $OUT/probes.txt 2>&1
tail -1 $OUT/probes.txt
python -B $A/scripts/cmp_dll_key.py $OUT/probes $K r2a_east156_walkaway:wa_east_156 r2b_east163_walkaway:wa_east_163 r2c_south492_walkaway:wa_north_492 r3a_south492:north_492 r3b_east156_walkaway_back:wb_east_156 r4b_east150:east_150 r4c_east198:reb_198 h1_east176:east_176 east153:east_153 east156_nowalk:east_156 east161_nowalk:east_161 east163_nowalk:east_163 > $OUT/cmp.txt 2>&1
rm $R/Alundra.Tests/Arcs/H3e1T0ProbeTests.cs
dotnet build -c Release -p:CustomAfterMicrosoftCommonTargets=$SK -v q --nologo > $OUT/build2.txt 2>&1
tail -3 $OUT/build2.txt
N=Alundra.Tests
for p in 1 2 3 4 5 6 7; do
  case $p in
    1) F="FullyQualifiedName~$N.Ai.Objects.";;
    2) F="FullyQualifiedName~$N.Ai.Projectiles.";;
    3) F="FullyQualifiedName~$N.Ai.&FullyQualifiedName!~$N.Ai.Objects.&FullyQualifiedName!~$N.Ai.Projectiles.";;
    4) F="FullyQualifiedName~$N.Hero.Hero";;
    5) F="FullyQualifiedName~$N.Hero.&FullyQualifiedName!~$N.Hero.Hero";;
    6) F="FullyQualifiedName~$N.Arcs.|FullyQualifiedName~$N.Audio.|FullyQualifiedName~$N.Cameras.|FullyQualifiedName~$N.Cells.|FullyQualifiedName~$N.Combat.|FullyQualifiedName~$N.Dialogues.|FullyQualifiedName~$N.Entities.|FullyQualifiedName~$N.Events.";;
    7) F="FullyQualifiedName!~$N.Ai.&FullyQualifiedName!~$N.Hero.&FullyQualifiedName!~$N.Arcs.&FullyQualifiedName!~$N.Audio.&FullyQualifiedName!~$N.Cameras.&FullyQualifiedName!~$N.Cells.&FullyQualifiedName!~$N.Combat.&FullyQualifiedName!~$N.Dialogues.&FullyQualifiedName!~$N.Entities.&FullyQualifiedName!~$N.Events.";;
  esac
  dotnet test -c Release --no-build -p:CustomAfterMicrosoftCommonTargets=$SK --filter "$F" --blame-hang-timeout 60s > $OUT/part$p.txt 2>&1 &
done
wait
for p in 1 2 3 4 5 6 7; do echo "part$p $(tail -1 $OUT/part$p.txt | cut -c1-100)"; done
grep -h "^\s*\(Échec\|Failed\) " $OUT/part*.txt | sort | uniq > $OUT/failed.txt
wc -l $OUT/failed.txt
echo finished
