#!/bin/bash
# E20.h3e0b T2 replay: the probes of h3e1 T0 on the DLL as committed, against keys/m10. usage: replay.sh
SW=C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad
SK=$SW/e20e0a3b-exec/skipcopy.targets
R=/d/development/repo/alundra-casaengine-project-converter
A=$R/docs/plan-e20-annexe/e20-h3e/h3e1/t0/probes
K=$R/docs/plan-e20-annexe/e20-h3e/h3e0b/keys/m10
OUT=$SW/h3e0b-t2/probes
rm -rf $OUT; mkdir -p $OUT
cp $A/H3e1T0ProbeTests.cs.txt $R/Alundra.Tests/Arcs/H3e1T0ProbeTests.cs
cd $R/Alundra.Tests
dotnet build -c Release -p:CustomAfterMicrosoftCommonTargets=$SK -v q --nologo > $SW/h3e0b-t2/build1.txt 2>&1
tail -3 $SW/h3e0b-t2/build1.txt
H3E1_OUT=$OUT dotnet test -c Release --no-build -p:CustomAfterMicrosoftCommonTargets=$SK --filter FullyQualifiedName~H3e1T0ProbeTests --blame-hang-timeout 60s > $SW/h3e0b-t2/probes.txt 2>&1
tail -2 $SW/h3e0b-t2/probes.txt
rm $R/Alundra.Tests/Arcs/H3e1T0ProbeTests.cs
python -B $A/scripts/cmp_dll_key.py $OUT $K r2a_east156_walkaway:wa_east_156 r2b_east163_walkaway:wa_east_163 r2c_south492_walkaway:wa_north_492 r3a_south492:north_492 r3b_east156_walkaway_back:wb_east_156 r4b_east150:east_150 r4c_east198:reb_198 h1_east176:east_176 east153:east_153 east156_nowalk:east_156 east161_nowalk:east_161 east163_nowalk:east_163 > $SW/h3e0b-t2/cmp.txt 2>&1
wc -l $SW/h3e0b-t2/cmp.txt
