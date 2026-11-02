"""mutate2.py - E20.h4f2 T2: the removal proof, real mutants of Alundra/Hero/PlayerManager.cs and Alundra/Ai/Items/WaterTome1Ai.cs, applied by script, restored from a byte copy (SHA1 checked after each).
usage: python -I mutate2.py FIRST LAST FILTER OUTDIR [TAG]  (indices into MUTANTS, inclusive); writes OUTDIR/mNN.trx and OUTDIR/proof.txt"""
import hashlib
import re
import subprocess
import sys

R = 'D:/development/repo/alundra-casaengine-project-converter/'
PM = R + 'Alundra/Hero/PlayerManager.cs'
AI = R + 'Alundra/Ai/Items/WaterTome1Ai.cs'
SK = 'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets'

# (name, [(file, old, new), ...])
MUTANTS = [
    ('R1 the three entries 0x2E back to the stubs', [
        (PM, 'item == WaterTome1Item || item == WaterTome2Item ? TomeStart(player, item)', 'item == WaterTome1Item ? TomeStart(player, item)'),
        (PM, 'item == WaterTome2Item ? WaterTome1Ai.Drive(player, item) : item == SandCapeItem', 'item == SandCapeItem'),
        (PM, 'else if (item == WaterTome1Item || item == WaterTome2Item)', 'else if (item == WaterTome1Item)'),
    ]),
    ('R2 the cancellation entry of 0x2E alone back to the stub', [
        (PM, 'else if (item == WaterTome1Item || item == WaterTome2Item)', 'else if (item == WaterTome1Item)'),
    ]),
    ('R3 the object is ignored (the pilot always takes the branch of 0x2D)', [
        (AI, 'internal static int Drive(EntityScriptProxy hero, uint item, IReadOnlyList<EntityScriptProxy> entities, int count)\n    {\n', 'internal static int Drive(EntityScriptProxy hero, uint item, IReadOnlyList<EntityScriptProxy> entities, int count)\n    {\n        item = WaterTome1Item;\n'),
    ]),
    ('R4 the heal removed from the branch of the water 2', [
        (AI, 'HeroHeals.LargePotion(world, host.GameState, hero);', ''),
    ]),
    ('R5 the sound removed from the branch of the water 2', [
        (AI, 'host?.SoundPlayer?.PlaySfx(item == WaterTome1Item ? NativeEffects.LifeVesselSfx : NativeEffects.FullHealSfx);', 'if (item == WaterTome1Item) { host?.SoundPlayer?.PlaySfx(NativeEffects.LifeVesselSfx); }'),
    ]),
]

first, last, flt, outdir = int(sys.argv[1]), int(sys.argv[2]), sys.argv[3], sys.argv[4]
tag = sys.argv[5] if len(sys.argv) > 5 else ''
origs = {p: open(p, 'rb').read() for p in (PM, AI)}
digests = {p: hashlib.sha1(b).hexdigest() for p, b in origs.items()}
lines = []
for i in range(first, last + 1):
    name, edits = MUTANTS[i]
    texts = {p: origs[p].decode('utf-8') for p in origs}
    crlf = {p: '\r\n' in texts[p] for p in origs}
    norm = {p: texts[p].replace('\r\n', '\n') for p in origs}
    for p, old, new in edits:
        assert norm[p].count(old) == 1, (name, old[:60], norm[p].count(old))
        norm[p] = norm[p].replace(old, new)
    try:
        for p in origs:
            out = norm[p].replace('\n', '\r\n') if crlf[p] else norm[p]
            open(p, 'wb').write(out.encode('utf-8'))
        b = subprocess.run(['dotnet', 'build', R + 'Alundra.Tests', '-c', 'Release', '-p:CustomAfterMicrosoftCommonTargets=' + SK], capture_output=True, text=True, cwd=R)
        if ' error ' in b.stdout:
            lines.append(f'{name}: BUILD ERROR ' + [l for l in b.stdout.splitlines() if ' error ' in l][0][:200])
            continue
        trx = f'm{i:02d}{tag}.trx'
        subprocess.run(['dotnet', 'test', R + 'Alundra.Tests', '-c', 'Release', '--no-build', '-p:CustomAfterMicrosoftCommonTargets=' + SK, '--filter', flt, '--blame-hang-timeout', '60s', '--logger', 'trx;LogFileName=' + outdir + '/' + trx], capture_output=True, text=True, cwd=R, timeout=480)
        s = open(outdir + '/' + trx, encoding='utf-8').read()
        res = re.findall(r'<UnitTestResult [^>]*testName="([^"]+)"[^>]*outcome="(\w+)"', s)
        failed = sorted({n for n, o in res if o == 'Failed'})
        lines.append(f'## {name} [{tag or "all"}]: {len(failed)} failing of {len(res)}')
        lines.extend('  ' + n for n in failed)
    finally:
        for p in origs:
            open(p, 'wb').write(origs[p])
            assert hashlib.sha1(open(p, 'rb').read()).hexdigest() == digests[p]
open(outdir + '/proof.txt', 'a', encoding='utf-8').write('\n'.join(lines) + '\n')
print('\n'.join(l[:230] for l in lines))
