import os, subprocess, sys
REPO = 'D:/development/repo/alundra-casaengine-project-converter'
SK = 'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/e20e0a3b-exec/skipcopy.targets'
OUT = 'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/i2b-t2r/'
SF = 'Alundra/Physics/SlideForce.cs'
SM = 'Alundra/Physics/ScriptedMotion.cs'
WP = 'Alundra/Maps/WorldProxy.cs'
SP = 'Alundra/Entities/Spawning/EntitySpawnFactory.cs'
EP = 'Alundra/Entities/EntityScriptProxy.cs'

ADJX = '((forceX + TableX[index]) >> shift) + pushX'
ADJY = '((forceY + TableY[index]) >> shift) + pushY'
TICK = 'entity.TileAttributes & 0xF, entity.SlideEffectId);'

M = {
 'm01_push_shifted': (SF, [(ADJX, '(forceX + TableX[index] + pushX) >> shift'), (ADJY, '(forceY + TableY[index] + pushY) >> shift')]),
 'm02_push_not_zeroed': (SF, [('new SlideForceResult(adjustedX, adjustedY, 0, 0)', 'new SlideForceResult(adjustedX, adjustedY, pushX, pushY)')]),
 'm03_followcarrier_zeroes_push': (EP, [('        FinalForceZ = 0;\n        ForceAdjusted = 1;\n        CollidedWithEntityZ = 1;\n        XCollisionEntity = null;', '        FinalForceZ = 0;\n        PreviousAdjustedForceX = 0;\n        PreviousAdjustedForceY = 0;\n        ForceAdjusted = 1;\n        CollidedWithEntityZ = 1;\n        XCollisionEntity = null;')]),
 'm04_index_3_bits': (SF, [('var index = tableIndex & 0xF;', 'var index = tableIndex & 0x7;')]),
 'm05_tables_swapped': (SF, [('TableX[index]) >> shift) + pushX', 'TableY[index]) >> shift) + pushX'), ('TableY[index]) >> shift) + pushY', 'TableX[index]) >> shift) + pushY')]),
 'm06_table_after_shift': (SF, [(ADJX, '(forceX >> shift) + TableX[index] + pushX'), (ADJY, '(forceY >> shift) + TableY[index] + pushY')]),
 'm07_logical_shift': (SF, [(ADJX, '(int)((uint)(forceX + TableX[index]) >> shift) + pushX'), (ADJY, '(int)((uint)(forceY + TableY[index]) >> shift) + pushY')]),
 'm08_push_xy_swapped': (SF, [('>> shift) + pushX;', '>> shift) + pushYY;'), ('>> shift) + pushY;', '>> shift) + pushX;'), ('pushYY', 'pushY')]),
 'm09_peek_without_function': (SM, [('adjustedX = slide.AdjustedX;\n        adjustedY = slide.AdjustedY;\n    }', 'adjustedX = plannedX;\n        adjustedY = plannedY;\n    }')]),
 'm10_word_not_stored_adoption': (WP, [('proxy.SlideEffectId = EntitySpawnFactory.ResolveSlideEffectId(tileMapData);', '')]),
 'm11_word_not_stored_birth': (SP, [('proxy.SlideEffectId = ResolveSlideEffectId(tileMapData);', '')]),
 'm12_tick_takes_shift_0': (SM, [('entity.PreviousAdjustedForceY, ' + TICK, 'entity.PreviousAdjustedForceY, entity.TileAttributes & 0xF, 0);')]),
 'm13_shift_1_everywhere': (SM, [('entity.PreviousAdjustedForceY, ' + TICK, 'entity.PreviousAdjustedForceY, entity.TileAttributes & 0xF, 1);')]),
}


def run(cmd, log=None):
    p = subprocess.run(cmd, cwd=REPO, capture_output=True, text=True, encoding='utf-8', errors='replace')
    return p.returncode, p.stdout + p.stderr


def main(name):
    path, subs = M[name]
    full = os.path.join(REPO, path)
    s = open(full, encoding='utf-8', newline='').read()
    nl = '\r\n' if '\r\n' in s else '\n'
    t = s
    for old, new in subs:
        old = old.replace('\n', nl)
        new = new.replace('\n', nl)
        assert t.count(old) == 1, (name, old[:50], t.count(old))
        t = t.replace(old, new)
    try:
        open(full, 'w', encoding='utf-8', newline='').write(t)
        rc, out = run(['dotnet', 'build', 'Alundra.Tests/Alundra.Tests.csproj', '-c', 'Release', '-p:CustomAfterMicrosoftCommonTargets=' + SK, '-v', 'q', '--nologo'])
        if ' error ' in out and 'Erreur(s)' in out and '0 Erreur' not in out:
            print(name, 'BUILD FAILED')
            open(OUT + name + '.build.txt', 'w', encoding='utf-8').write(out)
            return
        rc, out = run(['dotnet', 'test', 'Alundra.Tests/Alundra.Tests.csproj', '-c', 'Release', '--no-build', '-p:CustomAfterMicrosoftCommonTargets=' + SK, '--filter', 'FullyQualifiedName~SlideForce|FullyQualifiedName~Hero.HeroObjectTops|FullyQualifiedName~CarryThrowWorld', '--blame-hang-timeout', '60s'])
        open(OUT + name + '.test.txt', 'w', encoding='utf-8').write(out)
        import re
        killers = sorted(set(re.findall(r'\s(?:Échoué|Failed|chou\S*)\s+Alundra\.Tests\.(\S+?)(?:\(|\s\[)', out)))
        last = [l for l in out.splitlines() if 'total' in l][-1:]
        print(name, last)
        for k in killers:
            print('   killed by', k)
    finally:
        rc, out = run(['git', 'checkout', '--', path])


main(sys.argv[1])
