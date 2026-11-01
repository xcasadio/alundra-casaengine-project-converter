"""mutants.py - E20.h4f1 T1 bis: real mutants of Alundra/Ai/Items/WaterTome1Ai.cs (the pilot Drive, and C75/OrbTick for the world tests), applied by script, built and run against the tests of the phase A2, then restored from a byte copy.
usage (from the repository root, in the foreground): python -B docs/plan-e20-annexe/e20-h4f1/t1bis/mutants/mutants.py FIRST LAST [FILTER]   (indices into MUTANTS, inclusive)
Each mutant: (name, old text, new text, the filter of the run, the test that must kill it). A mutant is killed when the filtered run reports at least one failure; the survivors are listed."""
import subprocess
import sys

SRC = "Alundra/Ai/Items/WaterTome1Ai.cs"
SK = "C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets"
DRIVER = "FullyQualifiedName~WaterTome1DriverTests"
BOTH = "FullyQualifiedName~WaterTome1DriverTests|FullyQualifiedName~WaterTome1WorldTests"
WORLD = "FullyQualifiedName~WaterTome1WorldTests"

MUTANTS = [
    # the pilot, killed by the vectors and the hand tests of the driver
    ("birth at every record passed (>=)", "if (counter == entry.Tick)", "if (counter >= entry.Tick)", DRIVER, "d1, d4"),
    ("a record after the counter does not end the loop", "if (counter < entry.Tick)\n            {\n                return StillInUse;\n            }", "if (counter < entry.Tick)\n            {\n                continue;\n            }", DRIVER, "d1, d4"),
    ("sentinel keeps the heal counter", "hero.ItemHealCounter = 0;\n        hero.ItemUsePhase = 1;", "hero.ItemUsePhase = 1;", DRIVER, "d1, d4"),
    ("sentinel without the phase 1", "hero.ItemHealCounter = 0;\n        hero.ItemUsePhase = 1;", "hero.ItemHealCounter = 0;", DRIVER, "d1, d4"),
    ("phase 1 chained after the sentinel", "hero.ItemUsePhase = 1;\n        return StillInUse;\n    }\n\n    private static void BirthOrb", "hero.ItemUsePhase = 1;\n        return Heal(hero);\n    }\n\n    private static void BirthOrb", DRIVER, "d1, d4"),
    ("no guard in the phase 0", "private static int Birth(EntityScriptProxy hero)\n    {\n        var guard = PlayerManager.TomeSlopeGuard(hero);", "private static int Birth(EntityScriptProxy hero)\n    {\n        var guard = 0;", DRIVER, "d1, d3"),
    ("no guard in the phase 1", "private static int Heal(EntityScriptProxy hero)\n    {\n        var guard = PlayerManager.TomeSlopeGuard(hero);", "private static int Heal(EntityScriptProxy hero)\n    {\n        var guard = 0;", DRIVER, "d1, d3"),
    ("a guard in the phase 2", "private static int Wait(EntityScriptProxy hero, IReadOnlyList<EntityScriptProxy> entities, int count)\n    {", "private static int Wait(EntityScriptProxy hero, IReadOnlyList<EntityScriptProxy> entities, int count)\n    {\n        if (PlayerManager.TomeSlopeGuard(hero) != 0)\n        {\n            return Finished;\n        }\n", DRIVER, "d1, d3"),
    ("orb 128 px above (Z + 0x800000)", "BirthLift = 0x80000;", "BirthLift = 0x800000;", DRIVER, "d1, d2"),
    ("+0x280 = p3 * counter", "TomeWords.WriteAiWord(orb, Step, entry.P3);", "TomeWords.WriteAiWord(orb, Step, entry.P3 * counter);", DRIVER, "d1, d7"),
    ("mode 0 at the birth", "BirthMode = 1;", "BirthMode = 0;", DRIVER, "d1, d7"),
    ("angle by 255", "(entry.Base + entry.P3 * counter) % 256", "(entry.Base + entry.P3 * counter) % 255", DRIVER, "d1, d7"),
    ("duration without the counter", "entry.Duration - counter", "entry.Duration", DRIVER, "d1, d7"),
    ("radius not reset", "TomeWords.WriteAiWord(orb, Radius, 0);", "TomeWords.WriteAiWord(orb, Radius, 1);", DRIVER, "d1, d7"),
    ("a refused birth ends the item", "if (orb is null)\n        {\n            return;\n        }", "if (orb is null)\n        {\n            hero.ItemUsePhase = 1;\n            return;\n        }", DRIVER, "d1, d2"),
    ("heal at the 29th call", "HealCall = 30;", "HealCall = 29;", DRIVER, "d1, d5"),
    ("heal at every call from the 30th", "if (call == HealCall)", "if (call >= HealCall)", DRIVER, "d1, d5"),
    ("end pose at the 59th call", "EndCall = 60;", "EndCall = 59;", DRIVER, "d1, d5"),
    ("end pose at the 61st call", "EndCall = 60;", "EndCall = 61;", DRIVER, "d1, d5"),
    ("the sound 0x30", "PlaySfx(NativeEffects.LifeVesselSfx)", "PlaySfx(0x30)", DRIVER, "d1, d5"),
    ("the sound twice", "host?.SoundPlayer?.PlaySfx(NativeEffects.LifeVesselSfx);", "host?.SoundPlayer?.PlaySfx(NativeEffects.LifeVesselSfx);\n            host?.SoundPlayer?.PlaySfx(NativeEffects.LifeVesselSfx);", DRIVER, "d1, d5"),
    ("no sound", "host?.SoundPlayer?.PlaySfx(NativeEffects.LifeVesselSfx);", "", DRIVER, "d1, d5"),
    ("the heal counter reset at every call of the phase 1", "var call = unchecked(hero.ItemHealCounter + 1);", "var call = unchecked(hero.ItemHealCounter + 1); if (call == 31) { call = 0; }", DRIVER, "d1"),
    ("end pose 0x33", "hero.TargetAnimationId = PlayerManager.TomeEndAnimationId;\n            hero.ItemUsePhase = 2;", "hero.TargetAnimationId = PlayerManager.TomeHoldAnimationId;\n            hero.ItemUsePhase = 2;", DRIVER, "d1, d5"),
    ("phase 2 waits for 0x33", "if (hero.TargetAnimationId == PlayerManager.TomeEndAnimationId)\n        {\n            return StillInUse;", "if (hero.TargetAnimationId == PlayerManager.TomeHoldAnimationId)\n        {\n            return StillInUse;", DRIVER, "d1, d6"),
    ("phase 2 sweep without the last case", "entity.Slot <= count && entity.SpriteType == OrbType", "entity.Slot < count && entity.SpriteType == OrbType", DRIVER, "d1, d6"),
    ("phase 2 sweep with the status 2 required", "entity.SpriteType == OrbType && TomeWords.ReadAiWord(entity, Duration) > 0", "entity.SpriteType == OrbType && entity.Status == EntityStatus.Normal && TomeWords.ReadAiWord(entity, Duration) > 0", DRIVER, "d1, d6"),
    ("phase 2 duration >= 0", "TomeWords.ReadAiWord(entity, Duration) > 0)", "TomeWords.ReadAiWord(entity, Duration) >= 0)", DRIVER, "d1, d6"),
    ("phase 2 any type", "entity.SpriteType == OrbType && TomeWords", "TomeWords", DRIVER, "d1, d6"),
    ("phase 2 count <= 0 not tested", "if (count <= 0)\n        {\n            return Finished;\n        }", "", DRIVER, "d1, d6"),
    ("phase 2 sweeps from the case 0", "entity.Slot >= 1 && entity.Slot <= count", "entity.Slot >= 0 && entity.Slot <= count", DRIVER, "d1"),
    ("table tick 41", "new TableEntry(40, 1024", "new TableEntry(41, 1024", BOTH, "t1, d1, w1"),
    ("heal in phase 1 on a free slot of the world: LargeHeart not called", "HeroHeals.LargeHeart(world, host.GameState, hero);", "", BOTH, "d1, d5, w1"),
    ("phase 1 chain: the end pose at the 60th only when exactly 60", "if (call >= EndCall)", "if (call == EndCall)", DRIVER, "d1, d5"),
    # C75, killed by the world tests as well as by the unit tests of the phase A1
    ("world: ellipse X factor 2", "SpellSineTable.Sin[angle] * radius * 3", "SpellSineTable.Sin[angle] * radius * 2", WORLD, "w1, w3"),
    ("world: push without the hero force", "+ hero.ForceX - orb.PosX", "- orb.PosX", WORLD, "w3"),
    ("world: the Z force without the 8 px", "- orb.PosZ + OrbitLift;", "- orb.PosZ;", WORLD, "w1, w9"),
    ("world: angle mask 0x7F", "& 0xFF;", "& 0x7F;", WORLD, "w1"),
    ("world: Circle inverted", "if (!held)\n            {\n                TomeWords.WriteAiWord(orb, Duration", "if (held)\n            {\n                TomeWords.WriteAiWord(orb, Duration", WORLD, "w4"),
    ("world: flags 0x2030", "ReleaseFlags = 0x2130;", "ReleaseFlags = 0x2030;", WORLD, "w1"),
    ("world: release ignores the nearest (the last result)", "found[0]", "found[found.Count - 1]", WORLD, "w2 (three, two_wrong_order)"),
    ("world: the cancellation without the effect Z frame", "unchecked(entity.PosZ + 1)); // the binary", "entity.PosZ); // the binary", WORLD, "w5"),
    ("world: the cancellation of any status", " || entity.Status != EntityStatus.Normal", "", WORLD, "w5"),
    ("world: the cancellation count exclusive", "entity.Slot > count ||", "entity.Slot >= count ||", WORLD, "w5 lock100"),
]


def run(args):
    return subprocess.run(args, capture_output=True, text=True, encoding="utf-8", errors="replace")


first, last = int(sys.argv[1]), int(sys.argv[2])
OVERRIDE = sys.argv[3] if len(sys.argv) > 3 else None  # a filter that replaces the mutant's own (the phase A1 tests, for a mutant the world tests do not see)
original = open(SRC, "rb").read()
text = original.decode("utf-8").replace("\r\n", "\n")
for index in range(first, min(last, len(MUTANTS) - 1) + 1):
    name, old, new, flt, killer = MUTANTS[index]
    if text.count(old) < 1:
        print("%2d %-52s NOT APPLIED (text not found)" % (index, name), flush=True)
        continue
    try:
        open(SRC, "wb").write(text.replace(old, new, 1).encode("utf-8"))
        build = run(["dotnet", "build", "Alundra.Tests", "-c", "Release", "-p:CustomAfterMicrosoftCommonTargets=" + SK])
        if " 0 Erreur" not in build.stdout and "0 Error" not in build.stdout:
            print("%2d %-52s BUILD ERROR" % (index, name), flush=True)
            continue
        test = run(["dotnet", "test", "Alundra.Tests", "-c", "Release", "--no-build", "-p:CustomAfterMicrosoftCommonTargets=" + SK, "--filter", OVERRIDE or flt, "--blame-hang-timeout", "60s"])
        failed = [l for l in test.stdout.splitlines() if l.strip().startswith(("Échoué ", "Failed "))]
        verdict = "KILLED" if failed else "SURVIVED"
        methods = sorted({f.strip().split("Tests.Ai.Items.")[-1].split("(")[0].split(" [")[0].split("_")[0] for f in failed})
        print("%2d %-52s %-8s %2d failing case(s) [%s] (expected: %s)" % (index, name, verdict, len(failed), ", ".join(methods), killer), flush=True)
    finally:
        open(SRC, "wb").write(original)
