"""mutants.py - E20.h4f1 T1: real mutants of Alundra/Ai/Items/WaterTome1Ai.cs, applied by script, built and run against the tests of the phase A1, then restored from a byte copy.
usage (from the repository root, in the foreground): python -B docs/plan-e20-annexe/e20-h4f1/t1/mutants/mutants.py FIRST LAST   (indices into MUTANTS, inclusive)
Each mutant: (name, old text, new text, the test that must kill it). A mutant is killed when the filtered run reports at least one failure; the survivors are listed."""
import subprocess
import sys

SRC = "Alundra/Ai/Items/WaterTome1Ai.cs"
SK = "C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets"
FILTER = "FullyQualifiedName~WaterTome1|FullyQualifiedName~TomeWordsTests"

MUTANTS = [
    ("bonus 64 -> 32", "NearBonus = 64;", "NearBonus = 32;", "k2 growth, k1"),
    ("no bonus below p0", "radius += step + (radius < near ? NearBonus : 0);", "radius += step;", "k2 growth, k1"),
    ("bonus while r <= p0", "radius < near ? NearBonus", "radius <= near ? NearBonus", "k1"),
    ("ellipse X factor 2", "SpellSineTable.Sin[angle] * radius * 3", "SpellSineTable.Sin[angle] * radius * 2", "k2 push, k1"),
    ("ellipse Y factor 3", "SpellSineTable.Cos[angle] * radius * 2", "SpellSineTable.Cos[angle] * radius * 3", "k2 push, k1"),
    ("sin and cos swapped", "SpellSineTable.Sin[angle] * radius * 3 + hero.ForceX - orb.PosX;\n            orb.PreviousAdjustedForceY = hero.PosY + SpellSineTable.Cos[angle] * radius * 2", "SpellSineTable.Cos[angle] * radius * 3 + hero.ForceX - orb.PosX;\n            orb.PreviousAdjustedForceY = hero.PosY + SpellSineTable.Sin[angle] * radius * 2", "k2 push, k1"),
    ("push without the hero force", "+ hero.ForceX - orb.PosX", "- orb.PosX", "k2 push, k1"),
    ("angle mask 0x7F", "& 0xFF;", "& 0x7F;", "k2 angle, k1"),
    ("mode never flips", "TomeWords.WriteAiWord(orb, Mode, mode ^ 1);", "TomeWords.WriteAiWord(orb, Mode, mode);", "k2 growth, k1"),
    ("Z force without the 8 px", "- orb.PosZ + OrbitLift;", "- orb.PosZ;", "k2 Z force, k1"),
    ("Circle inverted", "if (!held)\n            {\n                TomeWords.WriteAiWord(orb, Duration", "if (held)\n            {\n                TomeWords.WriteAiWord(orb, Duration", "k2 circle, k1"),
    ("duration down by 2", "TomeWords.ReadAiWord(orb, Duration) - 1);", "TomeWords.ReadAiWord(orb, Duration) - 2);", "k2 circle, k1"),
    ("key 0x3841", "AimKey = 0x3840;", "AimKey = 0x3841;", "k2 key 120 px"),
    ("key compared unsigned", "TargetQuery.DistanceKey(orb, found[0]) < AimKey", "(uint)TargetQuery.DistanceKey(orb, found[0]) < (uint)AimKey", "k2 corner, k1"),
    ("the last result instead of the first", "found[0]", "found[found.Count - 1]", "k2 first result only"),
    ("random bound 16", "DirectionBound = 32;", "DirectionBound = 16;", "k2 draw, k1"),
    ("flags 0x2030", "ReleaseFlags = 0x2130;", "ReleaseFlags = 0x2030;", "k2 flags, k1"),
    ("release Z force 0x80000", "ReleaseForceZ = 0xA0000;", "ReleaseForceZ = 0x80000;", "k2 flags, k1"),
    ("velocity X << 7", "AnimationTables.OffsetXList[direction] << 8", "AnimationTables.OffsetXList[direction] << 7", "k2, k1"),
    ("X and Y tables swapped", "TomeWords.Write274(orb, AnimationTables.OffsetXList[direction] << 8);\n        orb.DelayOrAngleOrEntityId = AnimationTables.OffsetYList[direction] << 8;", "TomeWords.Write274(orb, AnimationTables.OffsetYList[direction] << 8);\n        orb.DelayOrAngleOrEntityId = AnimationTables.OffsetXList[direction] << 8;", "k2, k1"),
    ("release once ignored", "if (releaseOnce)", "if (false)", "k2 release once, k3"),
    ("flight without the copy", "orb.PreviousAdjustedForceX = TomeWords.Read274(orb);", "orb.PreviousAdjustedForceX = 0;", "k2 flight, k1"),
    ("cancellation of any type", "entity.SpriteType != OrbType || ", "", "c2"),
    ("cancellation of any status", " || entity.Status != EntityStatus.Normal", "", "c2, c1"),
    ("cancellation count exclusive", "entity.Slot > count ||", "entity.Slot >= count ||", "c2, c1"),
    ("effect without the binary Z", "unchecked(entity.PosZ + 1)); // the binary", "entity.PosZ); // the binary", "c2, c1"),
    ("effect 25", "CancelEffect = 26;", "CancelEffect = 25;", "c2, c1"),
    ("type 430 registered too", "SpriteTypes = { 19 };", "SpriteTypes = { 19, 430 };", "e1"),
    ("table base 86", "new TableEntry(60, 1024, 3072, 16, 7, 85, 340)", "new TableEntry(60, 1024, 3072, 16, 7, 86, 340)", "t1"),
    ("table duration 339", "new TableEntry(80, 1024, 3072, 16, 7, 170, 340)", "new TableEntry(80, 1024, 3072, 16, 7, 170, 339)", "t1"),
]


def run(args):
    return subprocess.run(args, capture_output=True, text=True, encoding="utf-8", errors="replace")


first, last = int(sys.argv[1]), int(sys.argv[2])
original = open(SRC, "rb").read()
text = original.decode("utf-8").replace("\r\n", "\n")
for index in range(first, min(last, len(MUTANTS) - 1) + 1):
    name, old, new, killer = MUTANTS[index]
    if text.count(old) < 1:
        print("%2d %-40s NOT APPLIED (text not found)" % (index, name), flush=True)
        continue
    try:
        open(SRC, "wb").write(text.replace(old, new).encode("utf-8"))
        build = run(["dotnet", "build", "Alundra.Tests", "-c", "Release", "-p:CustomAfterMicrosoftCommonTargets=" + SK])
        if " 0 Erreur" not in build.stdout and "0 Error" not in build.stdout:
            print("%2d %-40s BUILD ERROR" % (index, name), flush=True)
            continue
        test = run(["dotnet", "test", "Alundra.Tests", "-c", "Release", "--no-build", "-p:CustomAfterMicrosoftCommonTargets=" + SK, "--filter", FILTER, "--blame-hang-timeout", "60s"])
        line = [l for l in test.stdout.splitlines() if l.startswith(("Échoué!", "Réussi!", "Failed!", "Passed!"))]
        failed = [l for l in test.stdout.splitlines() if l.strip().startswith(("Échoué ", "Failed "))]
        verdict = "KILLED" if failed else "SURVIVED"
        methods = sorted({f.strip().split("Tests.Ai.Items.")[-1].split("(")[0].split(" [")[0].split("_")[0] for f in failed})
        print("%2d %-40s %-8s %2d failing case(s) [%s] (expected: %s)" % (index, name, verdict, len(failed), ", ".join(methods), killer), flush=True)
    finally:
        open(SRC, "wb").write(original)
