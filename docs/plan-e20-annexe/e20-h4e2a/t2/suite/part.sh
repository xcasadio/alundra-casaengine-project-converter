#!/bin/bash
# usage: part.sh <Release|Debug> <parts...>
B=/c/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/vh4e2a
SK=C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets
N=Alundra.Tests
C=$1; shift
cd $B/iso/Alundra.Tests
for p in "$@"; do
case $p in
  1) F="FullyQualifiedName~$N.Ai.Objects.";;
  2) F="FullyQualifiedName~$N.Ai.Projectiles.";;
  3) F="FullyQualifiedName~$N.Ai.&FullyQualifiedName!~$N.Ai.Objects.&FullyQualifiedName!~$N.Ai.Projectiles.";;
  4) F="FullyQualifiedName~$N.Hero.Hero";;
  5) F="FullyQualifiedName~$N.Hero.&FullyQualifiedName!~$N.Hero.Hero";;
  6) F="FullyQualifiedName~$N.Arcs.|FullyQualifiedName~$N.Audio.|FullyQualifiedName~$N.Cameras.|FullyQualifiedName~$N.Cells.|FullyQualifiedName~$N.Combat.|FullyQualifiedName~$N.Dialogues.|FullyQualifiedName~$N.Entities.|FullyQualifiedName~$N.Events.";;
  7) F="FullyQualifiedName!~$N.Ai.&FullyQualifiedName!~$N.Hero.&FullyQualifiedName!~$N.Arcs.&FullyQualifiedName!~$N.Audio.&FullyQualifiedName!~$N.Cameras.&FullyQualifiedName!~$N.Cells.&FullyQualifiedName!~$N.Combat.&FullyQualifiedName!~$N.Dialogues.&FullyQualifiedName!~$N.Entities.&FullyQualifiedName!~$N.Events.";;
esac
if [ "$C" = "Release" ]; then EXTRA="-p:CustomAfterMicrosoftCommonTargets=$SK"; else EXTRA=""; fi
dotnet test -c $C --no-build $EXTRA --filter "$F" --blame-hang-timeout 60s > $B/part$p.$C.txt 2>&1 &
done
wait
for p in "$@"; do tail -1 $B/part$p.$C.txt | tr -d "\200-\377"; done
