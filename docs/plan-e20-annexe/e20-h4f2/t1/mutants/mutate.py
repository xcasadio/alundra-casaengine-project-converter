"""mutate.py - E20.h4f2 T1: real mutants of Alundra/Ai/Items/WaterTome1Ai.cs, applied by script, restored from a byte copy (cmp after).
usage: python -I mutate.py FIRST LAST FILTER OUTFILE  (indices into MUTANTS, inclusive)"""
import hashlib
import re
import subprocess
import sys

R = 'D:/development/repo/alundra-casaengine-project-converter/'
SRC = R + 'Alundra/Ai/Items/WaterTome1Ai.cs'
SK = 'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets'
TMP = 'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/h4f2/out/'

MUTANTS = [
    ('M01 the item is ignored: the table 1 for every item', 'item == WaterTome1Item ? Table : Table2', 'Table'),
    ('M02 the tables are swapped', 'item == WaterTome1Item ? Table : Table2', 'item != WaterTome1Item ? Table : Table2'),
    ('M03 the water 2 heals by the heart', 'HeroHeals.LargePotion(world, host.GameState, hero);', 'HeroHeals.LargeHeart(world, host.GameState, hero);'),
    ('M04 the water 2 plays the sound 0x31', 'item == WaterTome1Item ? NativeEffects.LifeVesselSfx : NativeEffects.FullHealSfx', 'NativeEffects.LifeVesselSfx'),
    ('M05 the heal at the 29th call', 'if (call == HealCall)', 'if (call == HealCall - 1)'),
    ('M06 the heal at the 30th call and every one after', 'if (call == HealCall)', 'if (call >= HealCall)'),
    ('M07 the end pose at the 59th call', 'if (call >= EndCall)', 'if (call >= EndCall - 1)'),
    ('M08 the end pose at the 61st call', 'if (call >= EndCall)', 'if (call >= EndCall + 1)'),
    ('M09 no sound for the water 2', 'host?.SoundPlayer?.PlaySfx(item == WaterTome1Item ? NativeEffects.LifeVesselSfx : NativeEffects.FullHealSfx);', 'if (item == WaterTome1Item) { host?.SoundPlayer?.PlaySfx(NativeEffects.LifeVesselSfx); }'),
    ('M10 the water 2 sound twice', 'host?.SoundPlayer?.PlaySfx(item == WaterTome1Item ? NativeEffects.LifeVesselSfx : NativeEffects.FullHealSfx);', 'host?.SoundPlayer?.PlaySfx(item == WaterTome1Item ? NativeEffects.LifeVesselSfx : NativeEffects.FullHealSfx); if (item != WaterTome1Item) { host?.SoundPlayer?.PlaySfx(NativeEffects.FullHealSfx); }'),
    ('M11 the angle by the unsigned remainder', 'TomeWords.WriteAiWord(orb, Angle, (entry.Base + entry.P3 * counter) % 256);', 'TomeWords.WriteAiWord(orb, Angle, (int)((uint)(entry.Base + entry.P3 * counter) % 256));'),
    ('M12 the step p3 times the counter in the step word (the decompilation)', 'TomeWords.WriteAiWord(orb, Step, entry.P3);', 'TomeWords.WriteAiWord(orb, Step, entry.P3 * counter);'),
    ('M13 the table 2 loses its last record', 'new TableEntry(140, 2048, 3072, 32, -6, 42, 390),', ''),
    ('M14 the table 2 base angle of the 5th record off by one', 'new TableEntry(120, 2048, 3072, 32, -6, 213, 390),', 'new TableEntry(120, 2048, 3072, 32, -6, 214, 390),'),
    ('M15 the table 2 step p3 of the big orbs +8 -> -8', 'new TableEntry(80, 3584, 3584, 0, 8, 170, 350),', 'new TableEntry(80, 3584, 3584, 0, -8, 170, 350),'),
    ('M16 the table 2 duration of the 4th record 390 -> 380', 'new TableEntry(100, 2048, 3072, 32, -6, 128, 390),', 'new TableEntry(100, 2048, 3072, 32, -6, 128, 380),'),
    ('M17 the birth is a lift of 4 px', 'private const int BirthLift = 0x80000;', 'private const int BirthLift = 0x40000;'),
    ('M18 the water 1 heals by the potion too', 'if (item == WaterTome1Item)\r\n                {\r\n                    HeroHeals.LargeHeart(world, host.GameState, hero);', 'if (item == WaterTome1Item + 1000)\r\n                {\r\n                    HeroHeals.LargeHeart(world, host.GameState, hero);'),
]

first, last, flt, out = int(sys.argv[1]), int(sys.argv[2]), sys.argv[3], sys.argv[4]
orig = open(SRC, 'rb').read()
digest = hashlib.sha1(orig).hexdigest()
text = orig.decode('utf-8')
lines = []
for i in range(first, last + 1):
    name, old, new = MUTANTS[i]
    if old not in text:
        old = old.replace('\r\n', '\n')
        o2 = old.replace('\n', '\r\n')
        assert o2 in text, ('mutant pattern not found', name)
        old = o2
    assert text.count(old) == 1, (name, text.count(old))
    open(SRC, 'wb').write(text.replace(old, new).encode('utf-8'))
    try:
        b = subprocess.run(['dotnet', 'build', R + 'Alundra.Tests', '-c', 'Release', '-p:CustomAfterMicrosoftCommonTargets=' + SK], capture_output=True, text=True, cwd=R)
        if ' error ' in b.stdout:
            lines.append(f'{name}: BUILD ERROR ' + [l for l in b.stdout.splitlines() if ' error ' in l][0][:200])
            continue
        trx = f'm{i:02d}.trx'
        t = subprocess.run(['dotnet', 'test', R + 'Alundra.Tests', '-c', 'Release', '--no-build', '-p:CustomAfterMicrosoftCommonTargets=' + SK, '--filter', flt, '--blame-hang-timeout', '60s', '--logger', 'trx;LogFileName=' + TMP + trx], capture_output=True, text=True, cwd=R)
        s = open(TMP + trx, encoding='utf-8').read()
        res = re.findall(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="(\w+)"', s)
        failed = sorted({n.split('(')[0].split('.')[-1][:60] + ('(' + n.split('(', 1)[1][:40] if '(' in n else '') for n, o in res if o == 'Failed'})
        lines.append(f'{name}: {"KILLED" if failed else "SURVIVED"} ({len(failed)} failing of {len(res)}): ' + '; '.join(failed[:6]))
    finally:
        open(SRC, 'wb').write(orig)
        assert hashlib.sha1(open(SRC, 'rb').read()).hexdigest() == digest
open(out, 'a', encoding='utf-8').write('\n'.join(lines) + '\n')
print('\n'.join(lines))
