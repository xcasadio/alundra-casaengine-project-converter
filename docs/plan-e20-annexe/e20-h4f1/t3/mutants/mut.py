"""mut.py - E20.h4f1 T3: real mutants of Alundra/Ai/Items/WaterTome1Ai.cs (the 84 non-equivalent mutants of the model carried to the C#, by family, and those of the DLL), applied by script,
built in Release (neutralised copy) and run against every WaterTome1* test, then restored from a byte copy (cmp identical, git diff of the source empty).
usage (from the repository root, in the foreground): python -B docs/plan-e20-annexe/e20-h4f1/t3/mutants/mut.py FIRST LAST
A mutant is killed when the run reports at least one failure; it is "as planned" when at least one of the tests the plan names for its family fails (the class + test prefix, e.g. DriverTests.D1)."""
import filecmp
import os
import re
import shutil
import subprocess
import sys

REPO = "D:/development/repo/alundra-casaengine-project-converter"
SRC = "Alundra/Ai/Items/WaterTome1Ai.cs"
SK = "C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets"
BACKUP = "C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/h4f1-t3/backup_WaterTome1Ai.cs"
OUT = REPO + "/docs/plan-e20-annexe/e20-h4f1/t3/mutants/mutants_out.txt"
FILTER = "FullyQualifiedName~WaterTome1"

# (family, name, old, new, the tests the plan names)
M = [
    # the table
    ("table", "table: the first and the third bases swapped", "new TableEntry(40, 1024, 3072, 16, 7, 0, 340)", "new TableEntry(40, 1024, 3072, 16, 7, 170, 340)", "AiTests.T1 DriverTests.D1"),
    ("table", "table: the second tick 61", "new TableEntry(60, 1024, 3072", "new TableEntry(61, 1024, 3072", "AiTests.T1 DriverTests.D1"),
    ("table", "table: p2 32 in the third record", "new TableEntry(80, 1024, 3072, 16,", "new TableEntry(80, 1024, 3072, 32,", "AiTests.T1 DriverTests.D1"),
    # the guard
    ("guard", "guard: phase 0 without the guard", "private static int Birth(EntityScriptProxy hero)\n    {\n        var guard = PlayerManager.TomeSlopeGuard(hero);", "private static int Birth(EntityScriptProxy hero)\n    {\n        var guard = 0;", "DriverTests.D1 DriverTests.D3 WorldTests.W5"),
    ("guard", "guard: phase 1 without the guard", "private static int Heal(EntityScriptProxy hero)\n    {\n        var guard = PlayerManager.TomeSlopeGuard(hero);", "private static int Heal(EntityScriptProxy hero)\n    {\n        var guard = 0;", "DriverTests.D1 DriverTests.D3 WorldTests.W5"),
    # the birth
    ("birth", "birth: the orb 128 px above the hero", "BirthLift = 0x80000;", "BirthLift = 0x800000;", "DriverTests.D1 DriverTests.D7 WorldTests.W1"),
    ("birth", "birth: +0x280 = p3 * counter", "TomeWords.WriteAiWord(orb, Step, entry.P3);", "TomeWords.WriteAiWord(orb, Step, entry.P3 * counter);", "DriverTests.D1 DriverTests.D7 WorldTests.W1"),
    ("birth", "birth: the angle by the floor modulo", "(entry.Base + entry.P3 * counter) % 256", "(((entry.Base + entry.P3 * counter) % 256) + 256) % 256", "DriverTests.D1 DriverTests.D7"),
    ("birth", "birth: the duration without the counter", "entry.Duration - counter", "entry.Duration", "DriverTests.D1 DriverTests.D7 WorldTests.W1"),
    ("birth", "birth: the radius not reset", "TomeWords.WriteAiWord(orb, Radius, 0);", "TomeWords.WriteAiWord(orb, Radius, 1);", "DriverTests.D1 DriverTests.D7"),
    ("birth", "birth: the mode 0", "BirthMode = 1;", "BirthMode = 0;", "DriverTests.D1 DriverTests.D7 WorldTests.W1"),
    ("birth", "birth: the angle ignores the counter", "(entry.Base + entry.P3 * counter) % 256", "(entry.Base + entry.P3) % 256", "DriverTests.D1 DriverTests.D7 WorldTests.W1"),
    ("birth", "birth: p2 takes the p1 value", "orb.ItemState = entry.P2;", "orb.ItemState = entry.P1;", "DriverTests.D1 DriverTests.D7 WorldTests.W1"),
    ("birth", "birth: a refused birth ends the item", "if (orb is null)\n        {\n            return;\n        }", "if (orb is null)\n        {\n            hero.ItemUsePhase = 1;\n            return;\n        }", "DriverTests.D1 DriverTests.D2"),
    ("birth", "birth: a birth for every record passed", "if (counter == entry.Tick)", "if (counter >= entry.Tick)", "DriverTests.D1 DriverTests.D4"),
    ("birth", "birth: the sentinel keeps the heal counter", "hero.ItemHealCounter = 0;\n        hero.ItemUsePhase = 1;", "hero.ItemUsePhase = 1;", "DriverTests.D1 DriverTests.D4"),
    ("birth", "birth: the phase 1 chained after the sentinel", "hero.ItemUsePhase = 1;\n        return StillInUse;\n    }\n\n    private static void BirthOrb", "hero.ItemUsePhase = 1;\n        return Heal(hero);\n    }\n\n    private static void BirthOrb", "DriverTests.D1 DriverTests.D4"),
    # the heal
    ("heal", "heal: at the 29th call", "HealCall = 30;", "HealCall = 29;", "DriverTests.D1 DriverTests.D5 WorldTests.W1"),
    ("heal", "heal: at every call from the 30th", "if (call == HealCall)", "if (call >= HealCall)", "DriverTests.D1 DriverTests.D5 WorldTests.W1"),
    ("heal", "heal: the sound 0x30", "PlaySfx(NativeEffects.LifeVesselSfx)", "PlaySfx(0x30)", "DriverTests.D1 DriverTests.D5"),
    ("heal", "heal: the sound played twice", "host?.SoundPlayer?.PlaySfx(NativeEffects.LifeVesselSfx);", "host?.SoundPlayer?.PlaySfx(NativeEffects.LifeVesselSfx);\n            host?.SoundPlayer?.PlaySfx(NativeEffects.LifeVesselSfx);", "DriverTests.D1 DriverTests.D5"),
    ("heal", "heal: the sound missing", "host?.SoundPlayer?.PlaySfx(NativeEffects.LifeVesselSfx);", "", "DriverTests.D1 DriverTests.D5"),
    ("heal", "heal: the end of the phase 1 at the 59th call", "EndCall = 60;", "EndCall = 59;", "DriverTests.D1 DriverTests.D5 WorldTests.W1"),
    ("heal", "heal: the end of the phase 1 at the 61st call", "EndCall = 60;", "EndCall = 61;", "DriverTests.D1 DriverTests.D5 WorldTests.W1"),
    ("heal", "heal: the end pose 0x33", "hero.TargetAnimationId = PlayerManager.TomeEndAnimationId;\n            hero.ItemUsePhase = 2;", "hero.TargetAnimationId = PlayerManager.TomeHoldAnimationId;\n            hero.ItemUsePhase = 2;", "DriverTests.D1 DriverTests.D5"),
    ("heal", "heal: LargeHeart not called", "HeroHeals.LargeHeart(world, host.GameState, hero);", "", "DriverTests.D5 WorldTests.W1"),
    # the phase 2
    ("wait", "wait: waits for 0x33", "if (hero.TargetAnimationId == PlayerManager.TomeEndAnimationId)\n        {\n            return StillInUse;", "if (hero.TargetAnimationId == PlayerManager.TomeHoldAnimationId)\n        {\n            return StillInUse;", "DriverTests.D1 DriverTests.D6"),
    ("wait", "wait: the sweep without the last case", "entity.Slot <= count && entity.SpriteType == OrbType", "entity.Slot < count && entity.SpriteType == OrbType", "DriverTests.D1 DriverTests.D6 WorldTests.W8"),
    ("wait", "wait: the status 2 required", "entity.SpriteType == OrbType && TomeWords.ReadAiWord(entity, Duration) > 0", "entity.SpriteType == OrbType && entity.Status == EntityStatus.Normal && TomeWords.ReadAiWord(entity, Duration) > 0", "DriverTests.D1 DriverTests.D6"),
    ("wait", "wait: the duration >= 0", "TomeWords.ReadAiWord(entity, Duration) > 0)", "TomeWords.ReadAiWord(entity, Duration) >= 0)", "DriverTests.D1 DriverTests.D6"),
    ("wait", "wait: any type", "entity.SpriteType == OrbType && TomeWords.ReadAiWord(entity, Duration) > 0)", "TomeWords.ReadAiWord(entity, Duration) > 0)", "DriverTests.D1 DriverTests.D6"),
    ("wait", "wait: the sweep from the case 0", "entity.Slot >= 1 && entity.Slot <= count", "entity.Slot >= 0 && entity.Slot <= count", "DriverTests.D6"),
    # the orbit and the release (C75)
    ("c75", "c75: the growth 64 -> 32", "NearBonus = 64;", "NearBonus = 32;", "AiTests.K1 AiTests.K2 WorldTests.W3"),
    ("c75", "c75: the ellipse Y factor 3", "SpellSineTable.Cos[angle] * radius * 2", "SpellSineTable.Cos[angle] * radius * 3", "AiTests.K1 AiTests.K2 WorldTests.W3"),
    ("c75", "c75: the ellipse X factor 2", "SpellSineTable.Sin[angle] * radius * 3", "SpellSineTable.Sin[angle] * radius * 2", "AiTests.K1 AiTests.K2 WorldTests.W3"),
    ("c75", "c75: the sine and the cosine swapped", "SpellSineTable.Sin[angle] * radius * 3 + hero.ForceX - orb.PosX;\n            orb.PreviousAdjustedForceY = hero.PosY + SpellSineTable.Cos[angle] * radius * 2", "SpellSineTable.Cos[angle] * radius * 3 + hero.ForceX - orb.PosX;\n            orb.PreviousAdjustedForceY = hero.PosY + SpellSineTable.Sin[angle] * radius * 2", "AiTests.K1 AiTests.K2 WorldTests.W3"),
    ("c75", "c75: the push without the hero force X", "+ hero.ForceX - orb.PosX", "- orb.PosX", "AiTests.K1 AiTests.K2 WorldTests.W3"),
    ("c75", "c75: the push without the hero force Y", "+ hero.ForceY - orb.PosY", "- orb.PosY", "AiTests.K1 AiTests.K2 WorldTests.W3"),
    ("c75", "c75: the angle mask 0x7F", "& 0xFF;", "& 0x7F;", "AiTests.K1 AiTests.K2 WorldTests.W1"),
    ("c75", "c75: the angle ignores the step", "(TomeWords.ReadAiWord(orb, Angle) + TomeWords.ReadAiWord(orb, Step)) & 0xFF", "TomeWords.ReadAiWord(orb, Angle) & 0xFF", "AiTests.K1 AiTests.K2 WorldTests.W1"),
    ("c75", "c75: the mode never flips", "TomeWords.WriteAiWord(orb, Mode, mode ^ 1);", "TomeWords.WriteAiWord(orb, Mode, mode);", "AiTests.K1 AiTests.K2"),
    ("c75", "c75: no snap at the target", "radius = target;\n                TomeWords", "TomeWords", "AiTests.K1 AiTests.K2"),
    ("c75", "c75: the radius not written", "TomeWords.WriteAiWord(orb, Radius, radius);\n            var angle", "var angle", "AiTests.K1 AiTests.K2 WorldTests.W1"),
    ("c75", "c75: the approach and the return swapped", "if (target < radius)", "if (target > radius)", "AiTests.K1 AiTests.K2"),
    ("c75", "c75: the growth test against p1", "radius < near ? NearBonus", "radius < orb.DelayOrAngleOrEntityId ? NearBonus", "AiTests.K1 AiTests.K2"),
    ("c75", "c75: the Circle inverted", "if (!held)\n            {\n                TomeWords.WriteAiWord(orb, Duration", "if (held)\n            {\n                TomeWords.WriteAiWord(orb, Duration", "AiTests.K2 WorldTests.W4"),
    ("c75", "c75: the duration decremented with the Circle held", "if (!held)\n            {\n                TomeWords.WriteAiWord(orb, Duration", "if (true)\n            {\n                TomeWords.WriteAiWord(orb, Duration", "AiTests.K2 WorldTests.W4"),
    ("c75", "c75: the Z force without the 8 px", "- orb.PosZ + OrbitLift;", "- orb.PosZ;", "AiTests.K1 AiTests.K2 WorldTests.W9"),
    ("c75", "c75: the Z force fixed in the air (not following the hero)", "orb.ForceZ = hero.PosZ - orb.PosZ + OrbitLift;", "orb.ForceZ = OrbitLift;", "WorldTests.W9"),
    ("c75", "c75: the release also in flight", "if (duration == 0)", "if (duration <= 0)", "AiTests.K1 AiTests.K2"),
    ("c75", "c75: the release without the push of the same tick", "Release(orb, entities, count, inclusiveBound, sortThreshold, releaseOnce);\n            }", "Release(orb, entities, count, inclusiveBound, sortThreshold, releaseOnce);\n                return;\n            }", "AiTests.K1 AiTests.K2"),
    ("c75", "c75: the key 0x3841", "AimKey = 0x3840;", "AimKey = 0x3841;", "AiTests.K1 AiTests.K2"),
    ("c75", "c75: the key compared unsigned", "TargetQuery.DistanceKey(orb, found[0]) < AimKey", "(uint)TargetQuery.DistanceKey(orb, found[0]) < (uint)AimKey", "AiTests.K1 AiTests.K2"),
    ("c75", "c75: the last result instead of the first", "TargetQuery.DistanceKey(orb, found[0]) < AimKey)\n        {\n            direction = (int)ScriptHelper.GetDirectionToTarget(unchecked(found[0].PosX - orb.PosX), unchecked(found[0].PosY - orb.PosY));", "TargetQuery.DistanceKey(orb, found[found.Count - 1]) < AimKey)\n        {\n            direction = (int)ScriptHelper.GetDirectionToTarget(unchecked(found[found.Count - 1].PosX - orb.PosX), unchecked(found[found.Count - 1].PosY - orb.PosY));", "AiTests.K1 AiTests.K2 WorldTests.W2"),
    ("c75", "c75: the mask of the query 5", "EntityFlags.ClassA, type", "5u, type", "AiTests.K1 AiTests.K2"),
    ("c75", "c75: the type & 7", "(orb.CurrentAttack?.Attribute ?? 0) & 0xF", "(orb.CurrentAttack?.Attribute ?? 0) & 0x7", "AiTests.K1 AiTests.K2"),
    ("c75", "c75: the draw bound 16", "DirectionBound = 32;", "DirectionBound = 16;", "AiTests.K1 AiTests.K2 WorldTests.W2"),
    ("c75", "c75: the flags without the gravity", "ReleaseFlags = 0x2130;", "ReleaseFlags = 0x2030;", "AiTests.K1 AiTests.K2 WorldTests.W1"),
    ("c75", "c75: the flags not written", "orb.Flags |= ReleaseFlags;", "", "AiTests.K1 AiTests.K2 WorldTests.W1"),
    ("c75", "c75: the Z force of the release 0x80000", "ReleaseForceZ = 0xA0000;", "ReleaseForceZ = 0x80000;", "AiTests.K1 AiTests.K2 WorldTests.W1"),
    ("c75", "c75: the velocity X << 7", "AnimationTables.OffsetXList[direction] << 8", "AnimationTables.OffsetXList[direction] << 7", "AiTests.K1 AiTests.K2"),
    ("c75", "c75: the velocity Y << 7", "AnimationTables.OffsetYList[direction] << 8", "AnimationTables.OffsetYList[direction] << 7", "AiTests.K1 AiTests.K2"),
    ("c75", "c75: the tables permuted", "TomeWords.Write274(orb, AnimationTables.OffsetXList[direction] << 8);\n        orb.DelayOrAngleOrEntityId = AnimationTables.OffsetYList[direction] << 8;", "TomeWords.Write274(orb, AnimationTables.OffsetYList[direction] << 8);\n        orb.DelayOrAngleOrEntityId = AnimationTables.OffsetXList[direction] << 8;", "AiTests.K1 AiTests.K2"),
    ("c75", "c75: the flight without the copy", "orb.PreviousAdjustedForceX = TomeWords.Read274(orb);", "orb.PreviousAdjustedForceX = 0;", "AiTests.K1 AiTests.K2"),
    ("c75", "c75: ReleaseOnce ignored", "if (releaseOnce)", "if (false)", "AiTests.K2 ProductionTests.P1 ProductionTests.P5"),
    # the cancellation
    ("cancel", "cancel: any type", "entity.SpriteType != OrbType || ", "", "AiTests.C2"),
    ("cancel", "cancel: the Deactivated orbs too", " || entity.Status != EntityStatus.Normal", "", "AiTests.C1 AiTests.C2"),
    ("cancel", "cancel: the count exclusive", "entity.Slot > count ||", "entity.Slot >= count ||", "AiTests.C1 AiTests.C2 WorldTests.W5"),
    ("cancel", "cancel: the effect without the Z frame", "unchecked(entity.PosZ + 1)); // the binary", "entity.PosZ); // the binary", "AiTests.C1 AiTests.C2"),
    ("cancel", "cancel: the effect 25", "CancelEffect = 26;", "CancelEffect = 25;", "AiTests.C1 AiTests.C2"),
    ("cancel", "cancel: the orb not destroyed", "        world.DestroyEntity(entity);\n        }\n    }\n\n    /// <summary>Registers", "        }\n    }\n\n    /// <summary>Registers", "AiTests.C1 AiTests.C2"),
    ("cancel", "cancel: the destruction before the effect", "var made = stage?.CreateNow(false, CancelEffect, 0, entity.PosX, entity.PosY, unchecked(entity.PosZ + 1)); // the binary's frame of Z (ADR-0026).", "world.DestroyEntity(entity);\n            var made = stage?.CreateNow(false, CancelEffect, 0, entity.PosX, entity.PosY, unchecked(entity.PosZ + 1)); // the binary's frame of Z (ADR-0026).", "AiTests.C1 AiTests.C2"),
    ("cancel", "cancel: the effect queued by Emit, not made at once", "var made = stage?.CreateNow(false, CancelEffect, 0, entity.PosX, entity.PosY, unchecked(entity.PosZ + 1)); // the binary's frame of Z (ADR-0026).", "EffectSlot? made = null; var qx = entity.PosX; var qy = entity.PosY; var qz = unchecked(entity.PosZ + 1); stage?.Emit(r => r.Create(false, CancelEffect, 0, qx, qy, qz));", "AiTests.C1 AiTests.C2"),
    # the DLL
    ("dll", "dll: (C, 75) also for the type 430", "SpriteTypes = { 19 };", "SpriteTypes = { 19, 430 };", "BirthTests.E1 ProductionTests.P6"),
]


def run(args):
    return subprocess.run(args, capture_output=True, text=True, encoding="utf-8", errors="replace")


def main():
    first, last = int(sys.argv[1]), int(sys.argv[2])
    path = REPO + "/" + SRC
    shutil.copyfile(path, BACKUP)
    original = open(path, "rb").read()
    text = original.decode("utf-8").replace("\r\n", "\n")
    crlf = b"\r\n" in original
    lines = []
    for i in range(first, min(last, len(M) - 1) + 1):
        family, name, old, new, killers = M[i]
        n = text.count(old)
        if n != 1:
            lines.append("%2d %-8s %-62s NOT APPLIED (%d occurrences)" % (i, family, name, n))
            print(lines[-1], flush=True)
            continue
        mutated = text.replace(old, new, 1)
        if crlf:
            mutated = mutated.replace("\n", "\r\n")
        try:
            open(path, "wb").write(mutated.encode("utf-8"))
            b = run(["dotnet", "build", REPO + "/Alundra.Tests", "-c", "Release", "-p:CustomAfterMicrosoftCommonTargets=" + SK])
            if " 0 Erreur" not in b.stdout:
                verdict = "BUILD ERROR " + " | ".join(l for l in b.stdout.splitlines() if "error" in l)[:300]
            else:
                t = run(["dotnet", "test", REPO + "/Alundra.Tests", "-c", "Release", "--no-build", "-p:CustomAfterMicrosoftCommonTargets=" + SK, "--filter", FILTER, "--blame-hang-timeout", "60s"])
                failed = sorted({re.sub(r"\(.*", "", l.strip()[len("Échoué "):]).strip() for l in t.stdout.splitlines() if l.strip().startswith("Échoué ")})
                short = sorted({re.sub(r"^.*WaterTome1", "", f).split("_")[0] for f in failed})
                named = killers.split()
                hit = [k for k in named if any(k.replace("Tests.", "Tests.") in f.replace("Alundra.Tests.Ai.Items.WaterTome1", "").replace("WaterTome1", "") for f in failed)]
                verdict = ("KILLED" if failed else "SURVIVED") + " by %d case(s): %s | named: %s | named killers hit: %s" % (len(failed), ", ".join(short), killers, ", ".join(hit) or "NONE")
        finally:
            open(path, "wb").write(original)
        same = filecmp.cmp(BACKUP, path, shallow=False)
        d = run(["git", "-C", REPO, "diff", "--quiet", "--", SRC]).returncode == 0
        lines.append("%2d %-8s %-62s %s | restored cmp=%s git-diff-empty=%s" % (i, family, name, verdict, same, d))
        print(lines[-1], flush=True)
    with open(OUT, "a", encoding="utf-8") as f:
        f.write("\n".join(lines) + "\n")


main()
