#!/bin/bash
# usage: mut.sh <Mxx>...
S=/c/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad
SK=C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets
R=D:/development/repo/alundra-casaengine-project-converter
mkdir -p $S/h3c-t3/mut
for M in "$@"; do
  python -B $R/docs/plan-e20-annexe/e20-h3c/t3/mutants/apply.py $R $M || { echo "$M apply failed"; git -C $R checkout -- Alundra/Ai/Items/BeansAi.cs; continue; }
  cd $R/Alundra.Tests
  dotnet build -c Release -p:CustomAfterMicrosoftCommonTargets=$SK > $S/h3c-t3/mut/$M.build.txt 2>&1
  if grep -q " 0 Erreur" $S/h3c-t3/mut/$M.build.txt; then
    dotnet test -c Release --no-build -p:CustomAfterMicrosoftCommonTargets=$SK --filter "FullyQualifiedName~Alundra.Tests.Ai.Items.Beans" --blame-hang-timeout 60s > $S/h3c-t3/mut/$M.txt 2>&1
    echo "$M: $(tail -n1 $S/h3c-t3/mut/$M.txt)"
  else
    echo "$M: BUILD FAILED"
  fi
  git -C $R checkout -- Alundra/Ai/Items/BeansAi.cs
  git -C $R diff --quiet -- Alundra Alundra.Tests && echo "$M: diff empty" || echo "$M: DIFF NOT EMPTY"
done
