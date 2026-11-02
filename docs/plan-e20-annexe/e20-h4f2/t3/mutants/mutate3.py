"""mutate3.py - E20.h4f2 T3: real mutants of Alundra/Ai/Items/WaterTome1Ai.cs and Alundra/Hero/PlayerManager.cs, applied by script,
restored from a byte copy (SHA1 checked after each), built in Release with the neutralised copy, the targeted tests run, failing tests listed.
usage: python -I mutate3.py check                      (every pattern occurs exactly once; nothing is written)
       python -I mutate3.py run FIRST LAST OUTDIR      (indices into MUTANTS, inclusive); appends OUTDIR/mutants_out.txt"""
import hashlib
import re
import subprocess
import sys

R = 'D:/development/repo/alundra-casaengine-project-converter/'
PM = R + 'Alundra/Hero/PlayerManager.cs'
AI = R + 'Alundra/Ai/Items/WaterTome1Ai.cs'
SK = 'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets'

F_AI = 'FullyQualifiedName~WaterTome1'
F_PM = 'FullyQualifiedName~WaterTome1|FullyQualifiedName~HeroItemUse|FullyQualifiedName~InstantItems|FullyQualifiedName~TomeStart'

W1 = 'item == WaterTome1Item'
SND = 'host?.SoundPlayer?.PlaySfx(item == WaterTome1Item ? NativeEffects.LifeVesselSfx : NativeEffects.FullHealSfx);'

# (name, filter, [(file, old, new), ...])  families of the plan: table, record, heal, sound, order, object, entries, plus the shared pilot/C75/cancel.
MUTANTS = [
    # --- table 2 (the 43 half-words)
    ('T01 table 2: record 1 tick 40 -> 41', F_AI, [(AI, 'new TableEntry(40, 3584, 3584, 0, 8, 0, 350),', 'new TableEntry(41, 3584, 3584, 0, 8, 0, 350),')]),
    ('T02 table 2: record 2 p0 3584 -> 3583', F_AI, [(AI, 'new TableEntry(60, 3584, 3584, 0, 8, 85, 350),', 'new TableEntry(60, 3583, 3584, 0, 8, 85, 350),')]),
    ('T03 table 2: record 3 p1 3584 -> 3585', F_AI, [(AI, 'new TableEntry(80, 3584, 3584, 0, 8, 170, 350),', 'new TableEntry(80, 3584, 3585, 0, 8, 170, 350),')]),
    ('T04 table 2: record 4 p2 32 -> 31', F_AI, [(AI, 'new TableEntry(100, 2048, 3072, 32, -6, 128, 390),', 'new TableEntry(100, 2048, 3072, 31, -6, 128, 390),')]),
    ('T05 table 2: record 5 p3 -6 -> 6', F_AI, [(AI, 'new TableEntry(120, 2048, 3072, 32, -6, 213, 390),', 'new TableEntry(120, 2048, 3072, 32, 6, 213, 390),')]),
    ('T06 table 2: record 6 base 42 -> 43', F_AI, [(AI, 'new TableEntry(140, 2048, 3072, 32, -6, 42, 390),', 'new TableEntry(140, 2048, 3072, 32, -6, 43, 390),')]),
    ('T07 table 2: record 2 duration 350 -> 351', F_AI, [(AI, 'new TableEntry(60, 3584, 3584, 0, 8, 85, 350),', 'new TableEntry(60, 3584, 3584, 0, 8, 85, 351),')]),
    ('T08 table 2: record 3 base 170 -> 171', F_AI, [(AI, 'new TableEntry(80, 3584, 3584, 0, 8, 170, 350),', 'new TableEntry(80, 3584, 3584, 0, 8, 171, 350),')]),
    ('T09 table 2: record 4 tick 100 -> 101', F_AI, [(AI, 'new TableEntry(100, 2048, 3072, 32, -6, 128, 390),', 'new TableEntry(101, 2048, 3072, 32, -6, 128, 390),')]),
    ('T10 table 2: record 1 p2 0 -> 1', F_AI, [(AI, 'new TableEntry(40, 3584, 3584, 0, 8, 0, 350),', 'new TableEntry(40, 3584, 3584, 1, 8, 0, 350),')]),
    ('T11 table 2: record 5 p0 2048 -> 2049', F_AI, [(AI, 'new TableEntry(120, 2048, 3072, 32, -6, 213, 390),', 'new TableEntry(120, 2049, 3072, 32, -6, 213, 390),')]),
    ('T12 table 2: record 6 p1 3072 -> 3071', F_AI, [(AI, 'new TableEntry(140, 2048, 3072, 32, -6, 42, 390),', 'new TableEntry(140, 2048, 3071, 32, -6, 42, 390),')]),
    ('T13 table 2: records 2 and 3 swapped', F_AI, [(AI, 'new TableEntry(60, 3584, 3584, 0, 8, 85, 350),\n        new TableEntry(80, 3584, 3584, 0, 8, 170, 350),', 'new TableEntry(80, 3584, 3584, 0, 8, 170, 350),\n        new TableEntry(60, 3584, 3584, 0, 8, 85, 350),')]),
    ('T14 table 2: record 1 lost', F_AI, [(AI, 'new TableEntry(40, 3584, 3584, 0, 8, 0, 350),\n', '')]),
    ('T15 table 2: the tables swapped for the item', F_AI, [(AI, 'foreach (var entry in item == WaterTome1Item ? Table : Table2)', 'foreach (var entry in item != WaterTome1Item ? Table : Table2)')]),
    # --- the object (the pilot, the heal, the sound)
    ('O01 the water 2 takes the table 1 only (the table is not read for the item)', F_AI, [(AI, 'foreach (var entry in item == WaterTome1Item ? Table : Table2)', 'foreach (var entry in Table)')]),
    ('O02 the water 1 takes the table 2', F_AI, [(AI, 'foreach (var entry in item == WaterTome1Item ? Table : Table2)', 'foreach (var entry in Table2)')]),
    ('O03 the heal of the water 2 is the heart', F_AI, [(AI, 'HeroHeals.LargePotion(world, host.GameState, hero); // no guard', 'HeroHeals.LargeHeart(world, host.GameState, hero); // no guard')]),
    ('O04 the heal of the water 1 is the potion', F_AI, [(AI, 'if (item == WaterTome1Item)\n                {\n                    HeroHeals.LargeHeart(', 'if (item == WaterTome1Item + 100)\n                {\n                    HeroHeals.LargeHeart(')]),
    ('O05 the sound of the water 2 is 0x31', F_AI, [(AI, SND, 'host?.SoundPlayer?.PlaySfx(NativeEffects.LifeVesselSfx);')]),
    ('O06 the sound of the water 1 is 0x30', F_AI, [(AI, SND, 'host?.SoundPlayer?.PlaySfx(NativeEffects.FullHealSfx);')]),
    ('O07 the sound of the water 2 absent', F_AI, [(AI, SND, 'if (item == WaterTome1Item) { host?.SoundPlayer?.PlaySfx(NativeEffects.LifeVesselSfx); }')]),
    ('O08 the sound of the water 2 played twice', F_AI, [(AI, SND, SND + ' ' + SND)]),
    ('O09 the sound before the heal', F_AI, [(AI, SND, ''), (AI, 'var host = hero.ScriptHost;\n            if (host is IEntityWorldContext world)', 'var host = hero.ScriptHost;\n            ' + SND + '\n            if (host is IEntityWorldContext world)')]),
    ('O10 the heal only when the life is not full (the guard of the great potion)', F_AI, [(AI, 'HeroHeals.LargePotion(world, host.GameState, hero); // no guard', 'if (hero.Hp < hero.HpMax) HeroHeals.LargePotion(world, host.GameState, hero); // no guard')]),
    ('O11 the sound only when the life is not full', F_AI, [(AI, SND, 'if (hero.Hp < hero.HpMax) { ' + SND + ' }')]),
    ('E01 [declared equivalent] the three comparisons read item != 0x2E', F_AI, [
        (AI, 'foreach (var entry in item == WaterTome1Item ? Table : Table2)', 'foreach (var entry in item != 0x2E ? Table : Table2)'),
        (AI, 'if (item == WaterTome1Item)\n                {\n                    HeroHeals.LargeHeart(', 'if (item != 0x2E)\n                {\n                    HeroHeals.LargeHeart('),
        (AI, SND, 'host?.SoundPlayer?.PlaySfx(item != 0x2E ? NativeEffects.LifeVesselSfx : NativeEffects.FullHealSfx);')]),
    # --- the pilot phases (shared)
    ('P01 the heal at the 31st call', F_AI, [(AI, 'private const int HealCall = 30;', 'private const int HealCall = 31;')]),
    ('P02 the end pose after the 60th call (>)', F_AI, [(AI, 'if (call >= EndCall)', 'if (call > EndCall)')]),
    ('P03 the sentinel does not reset the heal counter', F_AI, [(AI, '        hero.ItemHealCounter = 0;\n        hero.ItemUsePhase = 1;', '        hero.ItemUsePhase = 1;')]),
    ('P04 the sentinel goes to the phase 2', F_AI, [(AI, 'hero.ItemHealCounter = 0;\n        hero.ItemUsePhase = 1;', 'hero.ItemHealCounter = 0;\n        hero.ItemUsePhase = 2;')]),
    ('P05 the birth at counter >= tick', F_AI, [(AI, 'if (counter == entry.Tick)', 'if (counter >= entry.Tick)')]),
    ('P06 the loop stops at counter <= tick', F_AI, [(AI, 'if (counter < entry.Tick)', 'if (counter <= entry.Tick)')]),
    ('P07 the guard ignored in the phase 0', F_AI, [(AI, 'var guard = PlayerManager.TomeSlopeGuard(hero);\n        if (guard != 0)\n        {\n            return guard;\n        }\n\n        var counter', 'var counter')]),
    ('P08 the guard ignored in the phase 1', F_AI, [(AI, 'var guard = PlayerManager.TomeSlopeGuard(hero);\n        if (guard != 0)\n        {\n            return guard;\n        }\n\n        var call', 'var call')]),
    ('P09 the birth lift 8 px -> 8 px + 1', F_AI, [(AI, 'private const int BirthLift = 0x80000;', 'private const int BirthLift = 0x80001;')]),
    ('P10 the birth mode 1 -> 0', F_AI, [(AI, 'private const int BirthMode = 1;', 'private const int BirthMode = 0;')]),
    ('P11 the birth radius 0 -> 1', F_AI, [(AI, 'TomeWords.WriteAiWord(orb, Radius, 0);', 'TomeWords.WriteAiWord(orb, Radius, 1);')]),
    ('P12 the birth duration without the counter', F_AI, [(AI, 'TomeWords.WriteAiWord(orb, Duration, entry.Duration - counter);', 'TomeWords.WriteAiWord(orb, Duration, entry.Duration);')]),
    ('P13 the birth angle without the step', F_AI, [(AI, '(entry.Base + entry.P3 * counter) % 256); // the remainder', 'entry.Base % 256); // the remainder')]),
    ('P14 the birth p0 and p1 swapped', F_AI, [(AI, 'TomeWords.Write274(orb, entry.P0);\n            orb.DelayOrAngleOrEntityId = entry.P1;', 'TomeWords.Write274(orb, entry.P1);\n            orb.DelayOrAngleOrEntityId = entry.P0;')]),
    ('P15 the birth p2 is p3', F_AI, [(AI, 'orb.ItemState = entry.P2;', 'orb.ItemState = entry.P3;')]),
    ('P16 the birth at the hero Y for X', F_AI, [(AI, 'SpawnEntityBySpriteIndex(hero, false, OrbType, hero.PosX, hero.PosY,', 'SpawnEntityBySpriteIndex(hero, false, OrbType, hero.PosY, hero.PosY,')]),
    ('P17 the wait: the pose test answers Finished', F_AI, [(AI, 'if (hero.TargetAnimationId == PlayerManager.TomeEndAnimationId)\n        {\n            return StillInUse;', 'if (hero.TargetAnimationId == PlayerManager.TomeEndAnimationId)\n        {\n            return Finished;')]),
    ('P18 the wait: an orb with a duration of zero holds the item (>= 0)', F_AI, [(AI, 'TomeWords.ReadAiWord(entity, Duration) > 0)', 'TomeWords.ReadAiWord(entity, Duration) >= 0)')]),
    ('P19 the wait: the slot bound excluded (< count)', F_AI, [(AI, 'entity.Slot >= 1 && entity.Slot <= count && entity.SpriteType == OrbType', 'entity.Slot >= 1 && entity.Slot < count && entity.SpriteType == OrbType')]),
    ('P20 the wait: any sprite type holds the item', F_AI, [(AI, 'entity.Slot >= 1 && entity.Slot <= count && entity.SpriteType == OrbType', 'entity.Slot >= 1 && entity.Slot <= count')]),
    ('P21 [declared equivalent] the wait: count < 0 for count <= 0 (an empty sweep answers 1 as well)', F_AI, [(AI, 'if (count <= 0)\n        {\n            return Finished;', 'if (count < 0)\n        {\n            return Finished;')]),
    # --- C75 and the cancellation (shared with the water 1: the water 2 keys must see them)
    ('C01 the release repeats (ReleaseOnce false)', F_AI, [(AI, 'internal const bool ReleaseOnce = true;', 'internal const bool ReleaseOnce = false;')]),
    ('C02 the Circle read inverted', F_AI, [(AI, '(state.TickPad.ButtonsHold & CircleBit) != 0, ReleaseOnce);', '(state.TickPad.ButtonsHold & CircleBit) == 0, ReleaseOnce);')]),
    ('C03 the ellipse 3:2 becomes 2:2', F_AI, [(AI, 'SpellSineTable.Sin[angle] * radius * 3', 'SpellSineTable.Sin[angle] * radius * 2')]),
    ('C04 the orbit without the hero force X', F_AI, [(AI, 'radius * 3 + hero.ForceX - orb.PosX', 'radius * 3 - orb.PosX')]),
    ('C05 the orbit lift 8 px -> 7 px', F_AI, [(AI, 'private const int OrbitLift = 0x80000;', 'private const int OrbitLift = 0x70000;')]),
    ('C06 the near bonus 64 -> 32', F_AI, [(AI, 'private const int NearBonus = 64;', 'private const int NearBonus = 32;')]),
    ('C07 the aim key 0x3840 -> 0x3841', F_AI, [(AI, 'private const int AimKey = 0x3840;', 'private const int AimKey = 0x3841;')]),
    ('C08 the release Z force 0xA0000 -> 0x90000', F_AI, [(AI, 'private const int ReleaseForceZ = 0xA0000;', 'private const int ReleaseForceZ = 0x90000;')]),
    ('X01 the cancellation bound excluded (slot < count)', F_AI, [(AI, 'entity.Slot < 1 || entity.Slot > count ||', 'entity.Slot < 1 || entity.Slot >= count ||')]),
    ('X02 the cancellation takes the deactivated orbs too', F_AI, [(AI, ' || entity.Status != EntityStatus.Normal)', ')')]),
    ('X03 the cancellation effect 26 -> 27', F_AI, [(AI, 'private const int CancelEffect = 26;', 'private const int CancelEffect = 27;')]),
    ('X04 the cancellation effect at the raw Z (no +1)', F_AI, [(AI, 'unchecked(entity.PosZ + 1)); // the binary', 'entity.PosZ); // the binary')]),
    ('X05 the cancellation does not destroy', F_AI, [(AI, '            world.DestroyEntity(entity);\n', '')]),
    # --- the entries of the item in use (PlayerManager)
    ('E02 the constant of the water 2 is 0x2F', F_PM, [(PM, 'WaterTome2Item = 0x2E', 'WaterTome2Item = 0x2F')]),
    ('E03 the driver entry of 0x2E takes the water 1 pilot', F_PM, [(PM, 'item == WaterTome2Item ? WaterTome1Ai.Drive(player, item) : item == SandCapeItem', 'item == WaterTome2Item ? WaterTome1Ai.Drive(player) : item == SandCapeItem')]),
    ('E04 the cancellation entry of 0x2E removed', F_PM, [(PM, 'else if (item == WaterTome1Item || item == WaterTome2Item)', 'else if (item == WaterTome1Item)')]),
    ('E05 the start entry of 0x2E removed', F_PM, [(PM, 'item == WaterTome1Item || item == WaterTome2Item ? TomeStart(player, item)', 'item == WaterTome1Item ? TomeStart(player, item)')]),
]


def load():
    origs = {p: open(p, 'rb').read() for p in (PM, AI)}
    return origs, {p: hashlib.sha1(b).hexdigest() for p, b in origs.items()}


def apply(origs, edits):
    texts = {p: origs[p].decode('utf-8') for p in origs}
    crlf = {p: '\r\n' in texts[p] for p in origs}
    norm = {p: texts[p].replace('\r\n', '\n') for p in origs}
    for p, old, new in edits:
        assert norm[p].count(old) == 1, (old[:70], norm[p].count(old))
        norm[p] = norm[p].replace(old, new)
    return {p: (norm[p].replace('\n', '\r\n') if crlf[p] else norm[p]) for p in origs}


if sys.argv[1] == 'check':
    origs, _ = load()
    for i, (name, flt, edits) in enumerate(MUTANTS):
        try:
            apply(origs, edits)
        except AssertionError as e:
            print('BAD', i, name, e)
    print(len(MUTANTS), 'mutants checked')
    sys.exit(0)

idx = [int(x) for x in sys.argv[2].split(',')]
outdir = sys.argv[3]
origs, digests = load()
lines = []
for i in idx:
    name, flt, edits = MUTANTS[i]
    out = apply(origs, edits)
    try:
        for p in origs:
            open(p, 'wb').write(out[p].encode('utf-8'))
        b = subprocess.run(['dotnet', 'build', R + 'Alundra.Tests', '-c', 'Release', '-p:CustomAfterMicrosoftCommonTargets=' + SK], capture_output=True, text=True, cwd=R)
        if ' error ' in b.stdout:
            lines.append(f'#{i} {name}: BUILD ERROR ' + [l for l in b.stdout.splitlines() if ' error ' in l][0][:200])
            continue
        trx = f'm{i:02d}.trx'
        subprocess.run(['dotnet', 'test', R + 'Alundra.Tests', '-c', 'Release', '--no-build', '-p:CustomAfterMicrosoftCommonTargets=' + SK, '--filter', flt, '--blame-hang-timeout', '60s', '--logger', 'trx;LogFileName=' + outdir + '/' + trx], capture_output=True, text=True, cwd=R, timeout=540)
        s = open(outdir + '/' + trx, encoding='utf-8').read()
        res = re.findall(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="(\w+)"', s)
        failed = sorted({n for n, o in res if o == 'Failed'})
        classes = sorted({n.split('.')[-1].split('(')[0].split('_')[0] for n in failed})
        lines.append(f'#{i} {name}: {"KILLED" if failed else "SURVIVED"} ({len(failed)} failing of {len(res)}); prefixes: {" ".join(classes)}')
        lines.extend('    ' + n.split('.')[-1][:150] for n in failed[:4])
    finally:
        for p in origs:
            open(p, 'wb').write(origs[p])
            assert hashlib.sha1(open(p, 'rb').read()).hexdigest() == digests[p]
open(outdir + '/mutants_out.txt', 'a', encoding='utf-8').write('\n'.join(lines) + '\n')
print('\n'.join(l[:230] for l in lines))
