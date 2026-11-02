#!/bin/bash
# usage: run_mutant.sh <Mxx> [filter]   real mutation (mutate.py), Release build (copy neutralised), targeted suite, revert, git diff empty
R=D:/development/repo/alundra-casaengine-project-converter
SK=C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets
T=$R/docs/plan-e20-annexe/e20-h3d/t3
OUT=$T/mutants
FILT=${2:-FullyQualifiedName~MagicPot}
python -B $T/mutate.py apply $1 || exit 1
cd $R/Alundra.Tests
dotnet build -c Release -p:CustomAfterMicrosoftCommonTargets=$SK > $OUT/$1.build.txt 2>&1 || { echo "BUILD FAIL $1"; python -B $T/mutate.py revert; exit 1; }
dotnet test -c Release --no-build -p:CustomAfterMicrosoftCommonTargets=$SK --filter "$FILT" --blame-hang-timeout 60s > $OUT/$1.txt 2>&1
python -B $T/mutate.py revert
tail -1 $OUT/$1.txt
grep -E "^  (Échoué|Failed) " $OUT/$1.txt | sed -E 's/^  (Échoué|Failed) //; s/ \[[0-9.]+ ?m?s\]$//' | sort -u > $OUT/$1.failed.txt
echo "failed lines: $(wc -l < $OUT/$1.failed.txt)"
echo "diff lines after revert: $(git -C $R diff --stat -- Alundra Alundra.Tests | wc -l)"
