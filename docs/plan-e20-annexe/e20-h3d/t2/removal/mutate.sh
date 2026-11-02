#!/bin/bash
# the real mutation of the removal proof: delete the enrolment line (apply), or restore the file (revert).
R=/d/development/repo/alundra-casaengine-project-converter
if [ "$1" = "apply" ]; then
  sed -i '/^        MagicPotAi\.Register(registry);\r\?$/d' $R/Alundra/Ai/NativeSpriteRegistry.cs
else
  git -C D:/development/repo/alundra-casaengine-project-converter checkout -- Alundra/Ai/NativeSpriteRegistry.cs
fi
