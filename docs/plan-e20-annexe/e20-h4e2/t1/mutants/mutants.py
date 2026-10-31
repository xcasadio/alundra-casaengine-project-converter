"""Real mutants of the T1 code of E20.h4e2: apply by text replacement, build, run the three test classes, restore from a byte copy. usage: python -B mutants.py"""
import re
import shutil
import subprocess
import sys

REPO = "D:/development/repo/alundra-casaengine-project-converter"
SK = "C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets"
OUT = "C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/h4e2t1/"
AI = REPO + "/Alundra/Ai/Items/WindTome2Ai.cs"
FX = REPO + "/Alundra/Rendering/Effects/NativeEffects.cs"
TB = REPO + "/Alundra/Ai/Items/SpellSineTable.cs"

MUTANTS = [
    ("window X inclusive (>= instead of >)", AI, "absX > WindowX", "absX >= WindowX"),
    ("window X one raw unit wider", AI, "absX > WindowX", "absX > WindowX + 1"),
    ("window Y inclusive", AI, "absY > WindowY", "absY >= WindowY"),
    ("window Y one raw unit wider", AI, "absY > WindowY", "absY > WindowY + 1"),
    ("X and Y swapped in the window", AI, "if (absX > WindowX || absY > WindowY)", "if (absY > WindowX || absX > WindowY)"),
    ("Math.Abs on dx", AI, "var absX = dx < 0 ? unchecked(-dx) : dx;", "var absX = Math.Abs(dx);"),
    ("Math.Abs on dy", AI, "var absY = dy < 0 ? unchecked(-dy) : dy;", "var absY = Math.Abs(dy);"),
    ("stop at the first outside the window (D8)", AI, "                continue;\n            }\n\n            var index", "                return;\n            }\n\n            var index"),
    ("every candidate in the window is pulled", AI, "            candidate.PreviousAdjustedForceY = unchecked(SpellSineTable.Sin[index] << PushShiftY);\n            return;", "            candidate.PreviousAdjustedForceY = unchecked(SpellSineTable.Sin[index] << PushShiftY);"),
    ("push X accumulates (+=)", AI, "candidate.PreviousAdjustedForceX = unchecked((SpellSineTable.Cos[index]", "candidate.PreviousAdjustedForceX += unchecked((SpellSineTable.Cos[index]"),
    ("push factor 2", AI, "PushFactorX = 3", "PushFactorX = 2"),
    ("push shift X 9", AI, "PushShiftX = 8", "PushShiftX = 9"),
    ("push shift Y 8", AI, "PushShiftY = 9", "PushShiftY = 8"),
    ("direction shift 0x13", AI, "DirectionShift = 0x14", "DirectionShift = 0x13"),
    ("direction shift 0x10", AI, "DirectionShift = 0x14", "DirectionShift = 0x10"),
    ("tables swapped (sin for X, cos for Y)", AI, "unchecked((SpellSineTable.Cos[index] * PushFactorX) << PushShiftX)", "unchecked((SpellSineTable.Sin[index] * PushFactorX) << PushShiftX)"),
    ("type & 7", AI, "(tornado.CurrentAttack?.Attribute ?? 0) & 0xF", "(tornado.CurrentAttack?.Attribute ?? 0) & 7"),
    ("mask ClassA replaced by 4", AI, "tornado, EntityFlags.ClassA, type", "tornado, 4u, type"),
    ("push written on the tornado", AI, "candidate.PreviousAdjustedForceX = unchecked", "tornado.PreviousAdjustedForceX = unchecked"),
    ("cancellation count exclusive", AI, "entity.Slot > count ||", "entity.Slot >= count ||"),
    ("cancellation status 3 not 2", AI, "entity.Status != EntityStatus.Normal)", "entity.Status != EntityStatus.Deactivated)"),
    ("cancellation keeps the blocker", AI, "            entity.BlockedByEntity = null;\n            var z", "            var z"),
    ("cancellation does not deactivate", AI, "            entity.Status = EntityStatus.Deactivated;\n            entity.BlockedByEntity = null;", "            entity.BlockedByEntity = null;"),
    ("cancellation: 15 effects", AI, "k < NativeEffects.TornadoCancelEffectCount", "k < NativeEffects.TornadoCancelEffectCount - 1"),
    ("cancellation Z without the +1", AI, "var z = unchecked(entity.PosZ + 1);", "var z = unchecked(entity.PosZ);"),
    ("cancellation: any type", AI, "entity.SpriteType != TornadoType ||", "false ||"),
    ("effect 19", FX, "TornadoCancelEffect = 0x12", "TornadoCancelEffect = 0x13"),
    ("third draw unconditional", FX, "            var slot = create(false, TornadoCancelEffect, 0, x, y, z + r2);\n            if (slot == null)\n            {\n                return null;\n            }\n\n            var r3 = (int)(((ulong)(uint)GameRandom.Next() * 0x10001) >> 32);", "            var r3 = (int)(((ulong)(uint)GameRandom.Next() * 0x10001) >> 32);\n            var slot = create(false, TornadoCancelEffect, 0, x, y, z + r2);\n            if (slot == null)\n            {\n                return null;\n            }\n"),
    ("r2 bound 0x600000", FX, "* 0x600001", "* 0x600000"),
    ("r1 bound 0x21", FX, "GameRandom.Next() * 0x20)", "GameRandom.Next() * 0x21)"),
    ("force Z without the 0x8000 shift", FX, "slot.ForceZ = r3 - 0x8000;", "slot.ForceZ = r3;"),
    ("forces from the Y table for X", FX, "slot.ForceX = AnimationTables.OffsetXList[r1] << 9;", "slot.ForceX = AnimationTables.OffsetYList[r1] << 9;"),
    ("force shift 8", FX, "slot.ForceX = AnimationTables.OffsetXList[r1] << 9;", "slot.ForceX = AnimationTables.OffsetXList[r1] << 8;"),
    ("cosine one entry off", TB, "cos[i] = Sin[(i + 64) & 255];", "cos[i] = Sin[(i + 65) & 255];"),
    ("registered for the type 154 too", AI, "internal static readonly int[] SpriteTypes = { 24 };", "internal static readonly int[] SpriteTypes = { 24, 154 };"),
    ("Register without the key", AI, "=> registry.Register(ScriptHelper.ProgramCTick, TornadoCode, SpriteTypes, (entity, context, state) => TornadoTick(entity, context));", "=> registry.Register(ScriptHelper.ProgramCTick, TornadoCode + 1, SpriteTypes, (entity, context, state) => TornadoTick(entity, context));"),
    ("production settings: exclusive bound", AI, "=> TornadoTick(tornado, context.SpawnedEntities, TargetQuery.StoredCount(context.SpawnedEntities));", "=> TornadoTick(tornado, context.SpawnedEntities, TargetQuery.StoredCount(context.SpawnedEntities), false);"),
    ("production settings: sort from 3", AI, "=> TornadoTick(tornado, context.SpawnedEntities, TargetQuery.StoredCount(context.SpawnedEntities));", "=> TornadoTick(tornado, context.SpawnedEntities, TargetQuery.StoredCount(context.SpawnedEntities), true, 3);"),
]


def run(cmd):
    return subprocess.run(cmd, shell=True, capture_output=True, text=True, cwd=REPO, encoding='utf-8', errors='replace')


def main():
    only = [int(a) for a in sys.argv[1:]]
    results = []
    for number, (name, path, old, new) in enumerate(MUTANTS):
        if only and number not in only:
            continue
        original = open(path, "rb").read()
        text = original.decode("utf-8")
        crlf = "\r\n" in text
        norm = text.replace("\r\n", "\n")
        if norm.count(old) != 1:
            results.append((number, name, "SKIPPED: pattern found %d times" % norm.count(old)))
            continue
        mutated = norm.replace(old, new)
        if crlf:
            mutated = mutated.replace("\n", "\r\n")
        try:
            open(path, "wb").write(mutated.encode("utf-8"))
            build = run('dotnet build Alundra.Tests -c Release -p:CustomAfterMicrosoftCommonTargets="%s" 2>&1' % SK)
            if " 0 Erreur(s)" not in build.stdout:
                results.append((number, name, "BUILD FAILED"))
                continue
            test = run('dotnet test Alundra.Tests -c Release --no-build -p:CustomAfterMicrosoftCommonTargets="%s" --filter "FullyQualifiedName~WindTome2AiTests|FullyQualifiedName~SpellSineTableTests|FullyQualifiedName~WindTome2BirthTests" --blame-hang-timeout 60s 2>&1' % SK)
            failed = sorted(set(re.findall(r"^\[xUnit\.net [^\]]*\]\s+(\S+?)(?:\(.*?\))? \[FAIL\]", test.stdout, re.M)))
            status = "KILLED by %d: %s" % (len(failed), "; ".join(f.split(".")[-1][:60] for f in failed[:4])) if failed else "SURVIVED"
            results.append((number, name, status))
        finally:
            open(path, "wb").write(original)
        print(results[-1], flush=True)
    with open(OUT + "mutants_out.txt", "w", encoding="utf-8") as f:
        for r in results:
            f.write("%d | %s | %s\n" % r)


main()
