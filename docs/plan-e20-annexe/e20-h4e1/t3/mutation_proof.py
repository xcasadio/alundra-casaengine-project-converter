import subprocess, sys, re
# E20.h4e1 T3: real mutations of the C# (the model's mutants ported), applied by script, the targeted suite run (Release, neutralised copy), then undone.
# usage: python -B mutation_proof.py name [name ...]   (one output file per mutant, <name>.txt, next to this script)
R = 'D:/development/repo/alundra-casaengine-project-converter'
SK = 'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets'
OUT = R + '/docs/plan-e20-annexe/e20-h4e1/t3/'
WM = 'Alundra/Ai/Items/WindTome1Ai.cs'
TQ = 'Alundra/Combat/TargetQuery.cs'
PM = 'Alundra/Hero/PlayerManager.cs'
FLOOR = 'born.PosZ <= born.FloorHeight'
KEY = 'return TargetQuery.DistanceKey(hero, candidate) < KeyBound ? candidate : null;'
SORT_CALL = 'Sort(results, distances, 0, results.Length - 1);'
STABLE = ('var ord = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.OrderBy(System.Linq.Enumerable.Range(0, results.Length), k => distances[k]));\n'
          '            var copy = (EntityScriptProxy[])results.Clone();\n'
          '            for (var k = 0; k < ord.Length; k++) { results[k] = copy[ord[k]]; }')
M = {
 # the pilot
 'gate_off': [(WM, 'if (!strikeDuringPose && hero.TargetAnimationId != PlayerManager.TomeHoldAnimationId)', 'if (false)')],
 'guard_result_ignored': [(WM, 'return guard;', 'return StillInUse;')],
 'guard_no_return': [(WM, 'if (guard != 0)', 'if (guard == 12345)')],
 'z_limit_60': [(WM, 'MaxHeightAbove = 0x500000;', 'MaxHeightAbove = 0x3C0000;')],
 'z_gate_off': [(WM, 'if (candidate.PosZ > unchecked(hero.PosZ + MaxHeightAbove))', 'if (false)')],
 'z_ge': [(WM, 'if (candidate.PosZ > unchecked(hero.PosZ + MaxHeightAbove))', 'if (candidate.PosZ >= unchecked(hero.PosZ + MaxHeightAbove))')],
 'last_ignored': [(WM, 'if (candidate.Slot == hero.ItemLastTargetSlot)', 'if (false)')],
 'last_not_set': [(WM, '            hero.ItemLastTargetSlot = target.Slot;\n', '')],
 'last_not_cleared_random': [(WM, '        hero.ItemLastTargetSlot = 0;\n    }\n\n    /// <summary>The target of a strike', '    }\n\n    /// <summary>The target of a strike')],
 'phase0_keeps_last': [(WM, '            hero.ItemLastTargetSlot = 0;\n            hero.ItemUsePhase = 1;', '            hero.ItemUsePhase = 1;')],
 'near_le': [(WM, 'DistanceKey(hero, candidate) < KeyBound', 'DistanceKey(hero, candidate) <= KeyBound')],
 'near_unsigned': [(WM, KEY, 'return (uint)TargetQuery.DistanceKey(hero, candidate) < (uint)KeyBound ? candidate : null;')],
 'far_continues': [(WM, KEY, 'if (TargetQuery.DistanceKey(hero, candidate) < KeyBound)\n            {\n                return candidate;\n            }\n\n            continue;')],
 'target_z_64': [(WM, 'unchecked(target.PosZ + BirthLift)', 'unchecked(target.PosZ + 0x400000)')],
 'target_xy_swapped': [(WM, 'target.PosX, target.PosY, unchecked(target.PosZ', 'target.PosY, target.PosX, unchecked(target.PosZ')],
 'dir_1': [(WM, 'unchecked(target.PosZ + BirthLift), 0)', 'unchecked(target.PosZ + BirthLift), 1)')],
 'forcez_4': [(WM, 'onTarget.ForceZ = BirthForceZ;', 'onTarget.ForceZ = unchecked((int)0xFFFC0000);')],
 'ground_check_in_target': [(WM, 'onTarget.ForceZ = BirthForceZ;', 'if (onTarget.PosZ <= onTarget.FloorHeight)\n                {\n                    world!.DestroyEntity(onTarget);\n                }\n                else\n                {\n                    onTarget.ForceZ = BirthForceZ;\n                }')],
 'last_only_if_spawned': [(WM, '            hero.ItemLastTargetSlot = target.Slot;\n            if (onTarget is not null)\n            {\n', '            if (onTarget is not null)\n            {\n                hero.ItemLastTargetSlot = target.Slot;\n')],
 'one_draw': [(WM, 'var y = EnemyHelpers.Below(RandomYBound);', 'var y = 0;')],
 'draw_order_swapped': [(WM, 'var x = EnemyHelpers.Below(RandomXBound);\n        var y = EnemyHelpers.Below(RandomYBound);', 'var y = EnemyHelpers.Below(RandomYBound);\n        var x = EnemyHelpers.Below(RandomXBound);')],
 'scale_swapped': [(WM, 'var x = EnemyHelpers.Below(RandomXBound);\n        var y = EnemyHelpers.Below(RandomYBound);', 'var x = EnemyHelpers.Below(RandomYBound);\n        var y = EnemyHelpers.Below(RandomXBound);')],
 'offset_wrong': [(WM, 'RandomXOrigin = 0x600000;', 'RandomXOrigin = 0x400000;')],
 'rand_z_64': [(WM, 'unchecked(hero.PosZ + BirthLift), 0);\n        if (born', 'unchecked(hero.PosZ + 0x400000), 0);\n        if (born')],
 'ground_check_off': [(WM, FLOOR, 'false')],
 'floor_strict': [(WM, FLOOR, 'born.PosZ < born.FloorHeight')],
 'floor_on_ground': [(WM, FLOOR, 'born.IsOnGround != 0')],
 'floor_shifted': [(WM, FLOOR, 'born.PosZ <= born.FloorHeight + 0x100000')],
 'fire_every_tick': [(WM, 'if (Table[next - 1] == counter)', 'if (true)')],
 'end_one_call_late': [(WM, 'if (Table[next] == Table[^1])', 'if (Table[next] == Table[^1] && counter > Table[next - 1])')],
 'end_no_phase': [(WM, '                hero.ItemUsePhase = 2;\n', '')],
 'phase2_guard': [(WM, 'if (phase == 2)\n        {\n', 'if (phase == 2)\n        {\n            var guard2 = PlayerManager.TomeSlopeGuard(hero);\n            if (guard2 != 0)\n            {\n                return guard2;\n            }\n\n')],
 'phase2_inverted': [(WM, '== PlayerManager.TomeEndAnimationId ? StillInUse : Finished', '!= PlayerManager.TomeEndAnimationId ? StillInUse : Finished')],
 'other_phase_finishes': [(WM, '        return StillInUse;\n    }\n\n    private static void Strike', '        return Finished;\n    }\n\n    private static void Strike')],
 'table_loop_lt': [(WM, 'Table[next] <= counter', 'Table[next] < counter')],
 'table_first_31': [(WM, '{ 30, 40,', '{ 31, 40,')],
 'settings_ignored': [(WM, 'Strike(hero, count, inclusiveBound, sortThreshold);', 'Strike(hero, count, true, 2);')],
 'count_zero': [(WM, 'count ?? TargetQuery.StoredCount(entities)', 'count ?? 0')],
 'q_type10': [(WM, 'AttackType = 11;', 'AttackType = 10;')],
 # the query and the key (h4b1 code, the vector tests of h4b1 and the tests of h4e1)
 'q_inclusive': [(TQ, 'var last = inclusiveBound ? count : count - 1;', 'var last = count - 1;')],
 'q_sort2': [(TQ, 'found.Count >= sortThreshold && found.Count > 0', 'found.Count >= sortThreshold + 1 && found.Count > 0')],
 'q_sort_stable': [(TQ, SORT_CALL, STABLE)],
 'q_mask2': [(TQ, '(entity.Flags & mask) == 0', '(entity.Flags & 2u) == 0')],
 'q_no_status': [(TQ, '!entity.Status.IsActive()\n                || entity.BlockedByEntity', 'entity.BlockedByEntity')],
 'q_no_blocked': [(TQ, '                || entity.BlockedByEntity != null\n', '')],
 'q_no_c1cc': [(TQ, '                || entity.FrameCollisionTickCounter != 0\n', '')],
 'q_no_c1d0': [(TQ, '                || entity.DamagedTickCounter != 0\n', '')],
 'q_no_b4': [(TQ, '\n                || (entity.HitAnimByte & 0x40) != 0)', ')')],
 'q_no_fiche': [(TQ, 'if (sheet == null || (sheet.ByteAt(2 + type) & 0xC0) == 0x80)', 'if (sheet != null && (sheet.ByteAt(2 + type) & 0xC0) == 0x80)')],
 'q_resp_c0': [(TQ, '(sheet.ByteAt(2 + type) & 0xC0) == 0x80', '(sheet.ByteAt(2 + type) & 0x80) == 0x80')],
 'pivot_signed': [(TQ, 'while (keys[i] < pivot)', 'while ((int)keys[i] < (int)pivot)'), (TQ, 'while (pivot < keys[j])', 'while ((int)pivot < (int)keys[j])')],
 'swap_le': [(TQ, 'if (i < j)\n            {\n                (keys', 'if (i <= j)\n            {\n                (keys')],
 'key_shift_logical': [(TQ, 'var dx = (entity.PosX - caller.PosX) >> 16;\n            var dy = (entity.PosY - caller.PosY) >> 16;', 'var dx = (int)((uint)(entity.PosX - caller.PosX) >> 16);\n            var dy = (int)((uint)(entity.PosY - caller.PosY) >> 16);')],
 'key_dy_only': [(TQ, 'return (uint)(dx * dx + dy * dy);', 'return (uint)(dy * dy);')],
}
import os
FLT = os.environ.get('MUT_FILTER', 'FullyQualifiedName~WindTome1|FullyQualifiedName~TargetQuery')
for name in sys.argv[1:]:
    saved = {}
    for path, old, new in M[name]:
        full = R + '/' + path
        if path not in saved:
            saved[path] = open(full, encoding='utf-8', newline='').read()
        s = open(full, encoding='utf-8', newline='').read()
        nl = '\r\n' if '\r\n' in s else '\n'
        o = old.replace('\n', nl); n = new.replace('\n', nl)
        assert s.count(o) == 1, (name, path, old[:50], s.count(o))
        open(full, 'w', encoding='utf-8', newline='').write(s.replace(o, n))
    try:
        out = subprocess.run(['dotnet', 'test', R + '/Alundra.Tests/Alundra.Tests.csproj', '-c', 'Release', '-p:CustomAfterMicrosoftCommonTargets=' + SK, '--filter', FLT, '--blame-hang-timeout', '60s'], stdout=subprocess.PIPE, stderr=subprocess.STDOUT, text=True, encoding='utf-8', errors='replace').stdout
    finally:
        for path, s in saved.items():
            open(R + '/' + path, 'w', encoding='utf-8', newline='').write(s)
    failed = sorted(set(re.findall(r'Échoué (Alundra\.Tests.*?) \[', out)))
    diff = subprocess.run(['git', '-C', R, 'diff', '--stat', '--', 'Alundra'], capture_output=True, text=True).stdout.strip()
    lines = [name + ' ' + str(len(failed))]
    for f in failed:
        lines.append('   ' + f[len('Alundra.Tests.'):][:230])
    lines.append(str([l for l in out.splitlines() if 'Échoué!' in l or 'Réussi!' in l or ' error ' in l.lower()][:3]))
    if not any('Échoué!' in l or 'Réussi!' in l for l in out.splitlines()):
        lines.append('NO SUMMARY, raw tail: ' + ' | '.join(out.splitlines()[-12:])[-1500:])
    lines.append('git diff after: ' + ('empty' if not diff else diff))
    text = '\n'.join(lines) + '\n'
    open(OUT + name + '.txt', 'w', encoding='utf-8').write(text)
    print(text)
