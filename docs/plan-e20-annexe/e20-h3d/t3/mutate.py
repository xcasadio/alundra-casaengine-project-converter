#!/usr/bin/env python3
"""E20.h3d T3: real mutations of Alundra/Ai/Props/MagicPotAi.cs. usage: mutate.py apply <id> | revert (git checkout of the file)."""
import re, subprocess, sys
F = "D:/development/repo/alundra-casaengine-project-converter/Alundra/Ai/Props/MagicPotAi.cs"
RET = "            case Return:\n                pot.ForceZ = unchecked(RestZ(pot) - pot.PosZ) >> 1;\n"
M = {
 "M01": ("A20 without the marker", "        pot.HasLogicalZ = true;\n", ""),
 "M02": ("A20 does not write the rest word", "        pot.Bytes[0] = (byte)z;\n        pot.Bytes[1] = (byte)(z >> 8);\n        pot.Bytes[2] = (byte)(z >> 16);\n        pot.Bytes[3] = (byte)(z >> 24);\n", ""),
 "M03": ("the return without >> 1", RET, "            case Return:\n                pot.ForceZ = unchecked(RestZ(pot) - pot.PosZ);\n"),
 "M04": ("-0x8000 becomes -0x10000", "SinkForce = -0x8000;", "SinkForce = -0x10000;"),
 "M05": ("the hold without the guard H.ForceZ > 0", "if (hero != null && hero.ForceZ > 0)", "if (hero != null)"),
 "M06": ("0x98000 becomes 0x90000", "GreatJumpForce = 0x98000;", "GreatJumpForce = 0x90000;"),
 "M07": ("the spark cadence & 3 becomes & 7", "(pot.FrameCounter & 3) == 0", "(pot.FrameCounter & 7) == 0"),
 "M08": ("the draws without the effect obtained", "        if (spark == null)\n        {\n            return;\n        }\n", "        if (spark == null)\n        {\n            GameRandom.Next();\n            GameRandom.Next();\n            return;\n        }\n"),
 "M09": ("the +0x5C of the spark omitted", "        spark.ForceZ = 0x20000;\n", ""),
 "M10": ("the animation 3 does not return to 2", "            case Sinking:\n                if (!heroOnPot)\n                {\n                    pot.TargetAnimationId = Rest;\n                }\n", "            case Sinking:\n                if (!heroOnPot)\n                {\n                }\n"),
 "M11": ("the support compared to the proxy, not the logic entity", "ReferenceEquals(hero.RidingEntity, pot.LogicContextEntity)", "ReferenceEquals(hero.RidingEntity, pot)"),
 "M12": ("the animation 5 without the return", RET, "            case Return:\n"),
 "M13": ("the table of the animations shifted by one", None, None),
 "M14": ("the registration for another type", "internal const int SpriteType = 0x199;", "internal const int SpriteType = 0x19A;"),
 "M15": ("C74 acts at the animation 0", "            case Awakening:\n", "            case 0:\n            case Awakening:\n"),
 "M16": ("the spark one raw unit above dropped", "pot.PosZ + 1)", "pot.PosZ)"),
 "M17": ("the sinking force not written", "                pot.ForceZ = SinkForce;\n", ""),
 "M18": ("the great jump not given to the hero", "                        hero.ForceZ = GreatJumpForce;\n", ""),
 "M19": ("the spark ForceX offset 0x18000 becomes 0x10000", "- 0x18000)", "- 0x10000)"),
 "M20": ("the rest pull of the animation 2 without >> 1", "            case Rest:\n                pot.ForceZ = unchecked(RestZ(pot) - pot.PosZ) >> 1;\n", "            case Rest:\n                pot.ForceZ = unchecked(RestZ(pot) - pot.PosZ);\n"),
 "M21": ("the sinking animation not asked when the hero stands on the pot", "                pot.TargetAnimationId = Sinking;\n", ""),
}
if sys.argv[1] == "revert":
    subprocess.check_call(["git", "-C", "D:/development/repo/alundra-casaengine-project-converter", "checkout", "--", "Alundra/Ai/Props/MagicPotAi.cs"])
elif sys.argv[1] == "list":
    for k, v in M.items(): print(k, v[0])
else:
    k = sys.argv[1] if len(sys.argv) < 3 else sys.argv[2]
    s = open(F, newline="").read()
    crlf = "\r\n" in s
    s = s.replace("\r\n", "\n")
    if k == "M13":
        for a, b in [("Return = 5", "Return = 6"), ("Hold = 4", "Hold = 5"), ("Sinking = 3", "Sinking = 4"), ("Rest = 2", "Rest = 3"), ("Awakening = 1", "Awakening = 2")]:
            assert s.count(a) == 1; s = s.replace(a, b)
    else:
        _, old, new = M[k]
        assert s.count(old) == 1, (k, s.count(old))
        s = s.replace(old, new)
    if crlf: s = s.replace("\n", "\r\n")
    open(F, "w", newline="").write(s)
    print("applied", k, M[k][0])
