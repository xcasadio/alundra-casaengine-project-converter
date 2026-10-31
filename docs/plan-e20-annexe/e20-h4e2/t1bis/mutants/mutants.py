"""E20.h4e2 T1 bis - real mutants of WindTome2Ai.cs, applied by script, restored from a byte copy, git diff identical after.
usage: python -B mutants.py OUT.txt id1 id2 ...   (ids from MUTANTS; no ids = list them)"""
import subprocess
import sys
import re
import os

SRC = "D:/development/repo/alundra-casaengine-project-converter/Alundra/Ai/Items/WindTome2Ai.cs"
TESTS = "D:/development/repo/alundra-casaengine-project-converter/Alundra.Tests"
SK = "C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets"
FILTER = "FullyQualifiedName~WindTome2"

G0 = "private static int Birth(EntityScriptProxy hero)\n    {\n        var guard = PlayerManager.TomeSlopeGuard(hero);"
G1 = "private static int Wait(EntityScriptProxy hero)\n    {\n        var guard = PlayerManager.TomeSlopeGuard(hero);"

MUTANTS = {
    "guard_phase0_removed": (G0, G0.replace("PlayerManager.TomeSlopeGuard(hero)", "0")),
    "guard_phase1_removed": (G1, G1.replace("PlayerManager.TomeSlopeGuard(hero)", "0")),
    "hold_animation_is_cast": ("hero.TargetAnimationId != PlayerManager.TomeHoldAnimationId", "hero.TargetAnimationId != PlayerManager.TomeCastAnimationId"),
    "hold_animation_ignored": ("if (hero.TargetAnimationId != PlayerManager.TomeHoldAnimationId)", "if (false)"),
    "pointer_after_null_test": ("hero.ItemSpawnedEntity = tornado;\n        if (tornado is null)\n        {\n            return 1;\n        }", "if (tornado is null)\n        {\n            return 1;\n        }\n\n        hero.ItemSpawnedEntity = tornado;"),
    "chain_phase1_in_phase0 (equivalent, F3)": ("hero.ItemUsePhase = 1;\n        return 0;\n    }\n\n    private static int Wait", "hero.ItemUsePhase = 1;\n        return Wait(hero);\n    }\n\n    private static int Wait"),
    "phase_not_advanced_by_the_birth": ("hero.ItemUsePhase = 1;\n        return 0;\n    }\n\n    private static int Wait", "return 0;\n    }\n\n    private static int Wait"),
    "refused_birth_answers_0": ("if (tornado is null)\n        {\n            return 1;", "if (tornado is null)\n        {\n            return 0;"),
    "birth_answers_1": ("hero.ItemUsePhase = 1;\n        return 0;\n    }\n\n    private static int Wait", "hero.ItemUsePhase = 1;\n        return 1;\n    }\n\n    private static int Wait"),
    "identity_by_slot_alone": ("tornado is null || tornado.Status == EntityStatus.Destroyed || tornado.Slot < 0", "tornado is null || tornado.Slot < 0"),
    "identity_by_status_alone": ("tornado is null || tornado.Status == EntityStatus.Destroyed || tornado.Slot < 0", "tornado is null || tornado.Status == EntityStatus.Destroyed"),
    "identity_inverted": ("if (TornadoChanged(hero.ItemSpawnedEntity))", "if (!TornadoChanged(hero.ItemSpawnedEntity))"),
    "identity_ignored": ("if (TornadoChanged(hero.ItemSpawnedEntity))", "if (true)"),
    "status4_is_dead": ("tornado is null || tornado.Status == EntityStatus.Destroyed || tornado.Slot < 0", "tornado is null || tornado.Status == EntityStatus.Destroyed || tornado.Status == EntityStatus.FlagToDestroy || tornado.Slot < 0"),
    "phase2_guarded": ("return hero.TargetAnimationId == PlayerManager.TomeEndAnimationId ? 0 : 1;", "return PlayerManager.TomeSlopeGuard(hero) != 0 ? 1 : (hero.TargetAnimationId == PlayerManager.TomeEndAnimationId ? 0 : 1);"),
    "phase2_inverted": ("return hero.TargetAnimationId == PlayerManager.TomeEndAnimationId ? 0 : 1;", "return hero.TargetAnimationId == PlayerManager.TomeEndAnimationId ? 1 : 0;"),
    "end_animation_is_hold": ("hero.TargetAnimationId = PlayerManager.TomeEndAnimationId;", "hero.TargetAnimationId = PlayerManager.TomeHoldAnimationId;"),
    "end_animation_not_written": ("            hero.TargetAnimationId = PlayerManager.TomeEndAnimationId;\n            hero.ItemUsePhase = 2;", "            hero.ItemUsePhase = 2;"),
    "end_phase_not_written": ("hero.TargetAnimationId = PlayerManager.TomeEndAnimationId;\n            hero.ItemUsePhase = 2;", "hero.TargetAnimationId = PlayerManager.TomeEndAnimationId;"),
    "other_phase_answers_1": ("            default:\n                return 0;", "            default:\n                return 1;"),
    "birth_sprite_154": ("SpawnEntityBySpriteIndex(hero, false, TornadoType, hero.PosX", "SpawnEntityBySpriteIndex(hero, false, 154, hero.PosX"),
    "birth_z_plus_1": ("hero.PosY, hero.PosZ, 0)", "hero.PosY, hero.PosZ + 1, 0)"),
    "birth_direction_1": ("hero.PosY, hero.PosZ, 0)", "hero.PosY, hero.PosZ, 1)"),
    "birth_page_map": ("SpawnEntityBySpriteIndex(hero, false,", "SpawnEntityBySpriteIndex(hero, true,"),
    "missing_pointer_is_a_tornado": ("tornado is null || tornado.Status == EntityStatus.Destroyed || tornado.Slot < 0", "tornado is not null && (tornado.Status == EntityStatus.Destroyed || tornado.Slot < 0)"),
    "push_factor_2": ("private const int PushFactorX = 3;", "private const int PushFactorX = 2;"),
    "tornado_tick_neutralised": ("var type = (tornado.CurrentAttack?.Attribute ?? 0) & 0xF;", "if (entities.Count >= 0) { return; }\n        var type = (tornado.CurrentAttack?.Attribute ?? 0) & 0xF;"),
    "cancel_neutralised": ("    internal static void Cancel(EntityScriptProxy hero)\n    {", "    internal static void Cancel(EntityScriptProxy hero)\n    {\n        if (hero is not null) { return; }"),
    "cancel_overload_neutralised": ("    internal static void Cancel(EntityScriptProxy hero, IReadOnlyList<EntityScriptProxy> entities, int count, Func<bool, int, int, int, int, int, EffectSlot?> create)\n    {", "    internal static void Cancel(EntityScriptProxy hero, IReadOnlyList<EntityScriptProxy> entities, int count, Func<bool, int, int, int, int, int, EffectSlot?> create)\n    {\n        if (count >= -1) { return; }"),
}


def run(cmd, cwd, timeout=560):
    return subprocess.run(cmd, cwd=cwd, shell=True, capture_output=True, text=True, encoding='utf-8', errors='replace', timeout=timeout)


def main():
    out, ids = sys.argv[1], sys.argv[2:]
    if not ids:
        print("\n".join(MUTANTS))
        return
    original = open(SRC, "rb").read()
    text = original.decode("utf-8")
    log = open(out, "a", encoding="utf-8")
    try:
        for mid in ids:
            old, new = MUTANTS[mid]
            if text.count(old) != 1:
                log.write(f"{mid}: PATTERN COUNT {text.count(old)} - not applied\n")
                log.flush()
                continue
            open(SRC, "wb").write(text.replace(old, new).encode("utf-8"))
            b = run(f'dotnet build -c Release -p:CustomAfterMicrosoftCommonTargets={SK} 2>&1 | grep -E " error " | sort -u | head -3', TESTS)
            if b.stdout.strip():
                log.write(f"{mid}: BUILD ERROR {b.stdout.strip()[:200]}\n")
                log.flush()
                continue
            t = run(f'dotnet test -c Release --no-build -p:CustomAfterMicrosoftCommonTargets={SK} --filter "{FILTER}" --blame-hang-timeout 60s 2>&1', TESTS)
            summary = [l for l in t.stdout.splitlines() if re.search(r"total\s*:\s*\d+", l)]
            fails = [re.sub(r"^.*Alundra\.Tests\.Ai\.Items\.", "", l).replace(" [FAIL]", "").strip() for l in t.stdout.splitlines() if l.rstrip().endswith("[FAIL]")]
            failed = sorted({re.sub(r"\(.*", "", f).split("_")[0] for f in fails})
            names = fails
            open(out.replace('.txt', '.' + re.sub(r'[^a-z0-9_]', '', mid.lower()) + '.red.txt'), 'w', encoding='utf-8').write(chr(10).join(sorted(set(fails))))
            log.write(f"{mid}: {summary[-1] if summary else 'NO SUMMARY'}\n  red: {len(names)} cases of {', '.join(failed)}\n")
            log.flush()
    finally:
        open(SRC, "wb").write(original)
        log.close()


main()
