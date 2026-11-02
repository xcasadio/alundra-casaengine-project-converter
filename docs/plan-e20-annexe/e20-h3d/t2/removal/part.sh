#!/bin/bash
# usage: part.sh <1|2|3a|3b|4|5|6|7> <Release|Debug>   (the seven partitions of t0/suite/part.sh, the third split in two: Ai.Items. alone, then the rest of Ai.)
S=unused
SK=C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets
N=Alundra.Tests
case $1 in
  1) F="FullyQualifiedName~$N.Ai.Objects.";;
  2) F="FullyQualifiedName~$N.Ai.Projectiles.";;
  3a) F="FullyQualifiedName~$N.Ai.Items.";;
  3b) F="FullyQualifiedName~$N.Ai.&FullyQualifiedName!~$N.Ai.Objects.&FullyQualifiedName!~$N.Ai.Projectiles.&FullyQualifiedName!~$N.Ai.Items.";;
  4) F="FullyQualifiedName~$N.Hero.Hero";;
  5) F="FullyQualifiedName~$N.Hero.&FullyQualifiedName!~$N.Hero.Hero";;
  6) F="FullyQualifiedName~$N.Arcs.|FullyQualifiedName~$N.Audio.|FullyQualifiedName~$N.Cameras.|FullyQualifiedName~$N.Cells.|FullyQualifiedName~$N.Combat.|FullyQualifiedName~$N.Dialogues.|FullyQualifiedName~$N.Entities.|FullyQualifiedName~$N.Events.";;
  7) F="FullyQualifiedName!~$N.Ai.&FullyQualifiedName!~$N.Hero.&FullyQualifiedName!~$N.Arcs.&FullyQualifiedName!~$N.Audio.&FullyQualifiedName!~$N.Cameras.&FullyQualifiedName!~$N.Cells.&FullyQualifiedName!~$N.Combat.&FullyQualifiedName!~$N.Dialogues.&FullyQualifiedName!~$N.Entities.&FullyQualifiedName!~$N.Events.";;
esac
cd /d/development/repo/alundra-casaengine-project-converter/Alundra.Tests
if [ "$2" = "Release" ]; then
  EXTRA="-p:CustomAfterMicrosoftCommonTargets=$SK"
else
  EXTRA=""
fi
dotnet test -c $2 --no-build $EXTRA --filter "$F" --blame-hang-timeout 60s > /d/development/repo/alundra-casaengine-project-converter/docs/plan-e20-annexe/e20-h3d/t2/removal/part$1.$2.txt 2>&1
tail -1 /d/development/repo/alundra-casaengine-project-converter/docs/plan-e20-annexe/e20-h3d/t2/removal/part$1.$2.txt
