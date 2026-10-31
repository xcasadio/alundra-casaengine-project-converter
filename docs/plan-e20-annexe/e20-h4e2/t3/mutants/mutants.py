"""E20.h4e2 T3 - real mutants of the code of the slice, applied by script, restored from byte copies, git diff empty after.
usage: python -B mutants.py OUT_DIR id1 id2 ...   (no ids = list them)
Each mutant: build Release (copy neutralised), run its filter (narrow: every WindTome2 class and the sine tables; wide for the registry mutants), write the red names to OUT_DIR/<id>.red.txt and a line to OUT_DIR/summary.txt."""
import re
import subprocess
import sys

R = "D:/development/repo/alundra-casaengine-project-converter/"
TESTS = R + "Alundra.Tests"
SK = "C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets"
AI = R + "Alundra/Ai/Items/WindTome2Ai.cs"
FX = R + "Alundra/Rendering/Effects/NativeEffects.cs"
TB = R + "Alundra/Ai/Items/SpellSineTable.cs"
REG = R + "Alundra/Ai/NativeSpriteRegistry.cs"
PM = R + "Alundra/Hero/PlayerManager.cs"

NARROW = "FullyQualifiedName~WindTome2|FullyQualifiedName~SpellSine"
WIDE = "FullyQualifiedName~WindTome|FullyQualifiedName~NativeSpriteRegistryTests|FullyQualifiedName~LiftableAiRegistrationTests|FullyQualifiedName~ChargedArrowAiTests|FullyQualifiedName~WaveSwordLifeTests|FullyQualifiedName~BallFlamesTests|FullyQualifiedName~InstantItemsProductionTests|FullyQualifiedName~HeroItemUseTests|FullyQualifiedName~SpellSine"

TICK = "=> TornadoTick(tornado, context.SpawnedEntities, TargetQuery.StoredCount(context.SpawnedEntities));"
G0 = "private static int Birth(EntityScriptProxy hero)\n    {\n        var guard = PlayerManager.TomeSlopeGuard(hero);"
G1 = "private static int Wait(EntityScriptProxy hero)\n    {\n        var guard = PlayerManager.TomeSlopeGuard(hero);"
ID = "tornado is null || tornado.Status == EntityStatus.Destroyed || tornado.Slot < 0"

# id: (filter, [(file, old, new)])
M = {
    "win_x_inclusive": (NARROW, [(AI, "absX > WindowX", "absX >= WindowX")]),
    "win_y_inclusive": (NARROW, [(AI, "absY > WindowY", "absY >= WindowY")]),
    "win_y_wider": (NARROW, [(AI, "absY > WindowY", "absY > WindowY + 1")]),
    "xy_swapped": (NARROW, [(AI, "if (absX > WindowX || absY > WindowY)", "if (absY > WindowX || absX > WindowY)")]),
    "abs_dx": (NARROW, [(AI, "var absX = dx < 0 ? unchecked(-dx) : dx;", "var absX = Math.Abs(dx);")]),
    "abs_dy": (NARROW, [(AI, "var absY = dy < 0 ? unchecked(-dy) : dy;", "var absY = Math.Abs(dy);")]),
    "stop_at_first_outside_d8": (NARROW, [(AI, "                continue;\n            }\n\n            var index", "                return;\n            }\n\n            var index")]),
    "all_candidates_pushed": (NARROW, [(AI, "            candidate.PreviousAdjustedForceY = unchecked(SpellSineTable.Sin[index] << PushShiftY);\n            return;", "            candidate.PreviousAdjustedForceY = unchecked(SpellSineTable.Sin[index] << PushShiftY);")]),
    "push_x_accumulates": (NARROW, [(AI, "candidate.PreviousAdjustedForceX = unchecked((SpellSineTable.Cos[index]", "candidate.PreviousAdjustedForceX += unchecked((SpellSineTable.Cos[index]")]),
    "push_y_accumulates": (NARROW, [(AI, "candidate.PreviousAdjustedForceY = unchecked(SpellSineTable.Sin[index] << PushShiftY);", "candidate.PreviousAdjustedForceY += unchecked(SpellSineTable.Sin[index] << PushShiftY);")]),
    "push_factor_2": (NARROW, [(AI, "PushFactorX = 3", "PushFactorX = 2")]),
    "push_shift_x_9": (NARROW, [(AI, "PushShiftX = 8", "PushShiftX = 9")]),
    "push_shift_y_8": (NARROW, [(AI, "PushShiftY = 9", "PushShiftY = 8")]),
    "direction_shift_0x13": (NARROW, [(AI, "DirectionShift = 0x14", "DirectionShift = 0x13")]),
    "direction_shift_0x10": (NARROW, [(AI, "DirectionShift = 0x14", "DirectionShift = 0x10")]),
    "tables_swapped": (NARROW, [(AI, "unchecked((SpellSineTable.Cos[index] * PushFactorX) << PushShiftX)", "unchecked((SpellSineTable.Sin[index] * PushFactorX) << PushShiftX)")]),
    "type_and_7": (NARROW, [(AI, "(tornado.CurrentAttack?.Attribute ?? 0) & 0xF", "(tornado.CurrentAttack?.Attribute ?? 0) & 7")]),
    "mask_5": (NARROW, [(AI, "tornado, EntityFlags.ClassA, type", "tornado, 5u, type")]),
    "mask_8": (NARROW, [(AI, "tornado, EntityFlags.ClassA, type", "tornado, 8u, type")]),
    "integer_pixels": (NARROW, [(AI, "var dx = unchecked(candidate.PosX - tornado.PosX);\n            var dy = unchecked(candidate.PosY - tornado.PosY);", "var dx = unchecked(((candidate.PosX >> 16) - (tornado.PosX >> 16)) << 16);\n            var dy = unchecked(((candidate.PosY >> 16) - (tornado.PosY >> 16)) << 16);")]),
    "push_on_the_tornado": (NARROW, [(AI, "candidate.PreviousAdjustedForceX = unchecked", "tornado.PreviousAdjustedForceX = unchecked")]),
    "cancel_count_exclusive": (NARROW, [(AI, "entity.Slot > count ||", "entity.Slot >= count ||")]),
    "cancel_status_deactivated_not_normal": (NARROW, [(AI, "entity.Status != EntityStatus.Normal)", "entity.Status != EntityStatus.Deactivated)")]),
    "cancel_keeps_blocker": (NARROW, [(AI, "            entity.BlockedByEntity = null;\n            var z", "            var z")]),
    "cancel_no_deactivate": (NARROW, [(AI, "            entity.Status = EntityStatus.Deactivated;\n            entity.BlockedByEntity = null;", "            entity.BlockedByEntity = null;")]),
    "cancel_15_effects": (NARROW, [(AI, "k < NativeEffects.TornadoCancelEffectCount", "k < NativeEffects.TornadoCancelEffectCount - 1")]),
    "cancel_z_without_plus_1": (NARROW, [(AI, "var z = unchecked(entity.PosZ + 1);", "var z = unchecked(entity.PosZ);")]),
    "cancel_any_type": (NARROW, [(AI, "entity.SpriteType != TornadoType ||", "false ||")]),
    "cancel_emit_not_create_now": (NARROW, [(AI, "stage?.CreateNow(mapTable, effect, animation, x, y, z));", "{ EffectSlot? queued = null; stage?.Emit(_ => { }); return queued; });")]),
    "effect_19": (NARROW, [(FX, "TornadoCancelEffect = 0x12", "TornadoCancelEffect = 0x13")]),
    "third_draw_unconditional": (NARROW, [(FX, "            var slot = create(false, TornadoCancelEffect, 0, x, y, z + r2);\n            if (slot == null)\n            {\n                return null;\n            }\n\n            var r3 = (int)(((ulong)(uint)GameRandom.Next() * 0x10001) >> 32);", "            var r3 = (int)(((ulong)(uint)GameRandom.Next() * 0x10001) >> 32);\n            var slot = create(false, TornadoCancelEffect, 0, x, y, z + r2);\n            if (slot == null)\n            {\n                return null;\n            }\n")]),
    "r2_bound_0x600000": (NARROW, [(FX, "* 0x600001", "* 0x600000")]),
    "r1_bound_0x21": (NARROW, [(FX, "GameRandom.Next() * 0x20)", "GameRandom.Next() * 0x21)")]),
    "force_z_without_shift": (NARROW, [(FX, "slot.ForceZ = r3 - 0x8000;", "slot.ForceZ = r3;")]),
    "force_x_from_y_table": (NARROW, [(FX, "slot.ForceX = AnimationTables.OffsetXList[r1] << 9;", "slot.ForceX = AnimationTables.OffsetYList[r1] << 9;")]),
    "force_shift_8": (NARROW, [(FX, "slot.ForceX = AnimationTables.OffsetXList[r1] << 9;", "slot.ForceX = AnimationTables.OffsetXList[r1] << 8;")]),
    "cosine_one_entry_off": (NARROW, [(TB, "cos[i] = Sin[(i + 64) & 255];", "cos[i] = Sin[(i + 65) & 255];")]),
    "registered_for_154": (WIDE, [(AI, "internal static readonly int[] SpriteTypes = { 24 };", "internal static readonly int[] SpriteTypes = { 24, 154 };")]),
    "register_other_code": (WIDE, [(AI, "TornadoCode, SpriteTypes, (entity", "TornadoCode + 1, SpriteTypes, (entity")]),
    "production_exclusive_bound": (NARROW, [(AI, TICK, "=> TornadoTick(tornado, context.SpawnedEntities, TargetQuery.StoredCount(context.SpawnedEntities), false);")]),
    "guard_phase0_removed": (NARROW, [(AI, G0, G0.replace("PlayerManager.TomeSlopeGuard(hero)", "0"))]),
    "guard_phase1_removed": (NARROW, [(AI, G1, G1.replace("PlayerManager.TomeSlopeGuard(hero)", "0"))]),
    "identity_by_slot_alone": (NARROW, [(AI, ID, "tornado is null || tornado.Slot < 0")]),
    "identity_inverted": (NARROW, [(AI, "if (TornadoChanged(hero.ItemSpawnedEntity))", "if (!TornadoChanged(hero.ItemSpawnedEntity))")]),
    "phase2_guarded": (NARROW, [(AI, "return hero.TargetAnimationId == PlayerManager.TomeEndAnimationId ? 0 : 1;", "return PlayerManager.TomeSlopeGuard(hero) != 0 ? 1 : (hero.TargetAnimationId == PlayerManager.TomeEndAnimationId ? 0 : 1);")]),
    "equivalent_chain_phase1_in_phase0_F3": (NARROW, [(AI, "hero.ItemUsePhase = 1;\n        return 0;\n    }\n\n    private static int Wait", "hero.ItemUsePhase = 1;\n        return Wait(hero);\n    }\n\n    private static int Wait")]),
    "equivalent_dy_le_0_to_lt_0_direction": (NARROW, [(R + "Alundra/Events/ScriptHelper.cs", "if (y < 1)", "if (y < 0)")]),
}


def run(cmd, cwd, timeout=590):
    return subprocess.run(cmd, cwd=cwd, shell=True, capture_output=True, text=True, encoding='utf-8', errors='replace', timeout=timeout)


def main():
    out, ids = sys.argv[1], sys.argv[2:]
    if not ids:
        print("\n".join(M))
        return
    files = {f for mid in ids for _, edits in [M[mid]] for f, *_ in edits}
    originals = {f: open(f, "rb").read() for f in files}
    log = open(out + "/summary.txt", "a", encoding="utf-8")
    try:
        for mid in ids:
            flt, edits = M[mid]
            texts = {f: originals[f].decode("utf-8") for f in files}
            crlf = {f: "\r\n" in texts[f] for f in files}
            texts = {f: t.replace("\r\n", "\n") for f, t in texts.items()}
            ok = True
            for f, old, new in edits:
                if texts[f].count(old) != 1:
                    log.write(f"{mid}: PATTERN COUNT {texts[f].count(old)} in {f} - not applied\n")
                    ok = False
                    break
                texts[f] = texts[f].replace(old, new)
            if not ok:
                log.flush()
                continue
            for f in {e[0] for e in edits}:
                t = texts[f].replace("\n", "\r\n") if crlf[f] else texts[f]
                open(f, "wb").write(t.encode("utf-8"))
            b = run(f'dotnet build -c Release -p:CustomAfterMicrosoftCommonTargets={SK} 2>&1 | grep -E " error " | sort -u | head -3', TESTS)
            if b.stdout.strip():
                log.write(f"{mid}: BUILD ERROR {b.stdout.strip()[:300]}\n")
            else:
                t = run(f'dotnet test -c Release --no-build -p:CustomAfterMicrosoftCommonTargets={SK} --filter "{flt}" --blame-hang-timeout 60s 2>&1', TESTS)
                summary = [l for l in t.stdout.splitlines() if re.search(r"total\s*:\s*\d+", l)]
                fails = sorted({re.sub(r"\s*\[.*$", "", l.strip()[len("Échoué "):]) for l in t.stdout.splitlines() if l.strip().startswith("Échoué ") and not l.strip().startswith("Échoué!")})
                open(f"{out}/{mid}.red.txt", "w", encoding="utf-8").write("\n".join(fails) + "\n")
                log.write(f"{mid}: {summary[-1].strip() if summary else 'NO SUMMARY'}\n")
            log.flush()
            for f in files:
                open(f, "wb").write(originals[f])
    finally:
        for f in files:
            open(f, "wb").write(originals[f])
        log.close()


main()
