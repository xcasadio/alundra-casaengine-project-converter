"""Per native pot: the nearest cells (Chebyshev radius <= 6) whose height is 3..6 units (48..96 px; 1 unit = 16 px, cell height << 20) above the pot's own cell; read-only, INFERENCE material for a recipe."""
import sys, collections
sys.stdout.reconfigure(encoding='utf-8')
sys.path.insert(0, r'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-feedback/h3c-beans/tools/corpus')
import m
MAPS = [12,14,15,17,77,139,144,145,342,356,380,407,431,439,447]
for mid in MAPS:
    mp = m.Map(mid)
    for r in mp.records:
        if 'Pot magique' not in r.get('EntityName', ''): continue
        tx, ty = int(r['XPos']) // 2, int(r['YPos']) // 2
        here = mp.cell('height', tx, ty)
        found = []
        for dy in range(-6, 7):
            for dx in range(-6, 7):
                cx, cy = tx + dx, ty + dy
                if 0 <= cx < mp.W and 0 <= cy < mp.H:
                    d = mp.cell('height', cx, cy) - here
                    if 3 <= d <= 6:
                        found.append((max(abs(dx), abs(dy)), d, cx, cy))
        found.sort()
        print('map %3d rec %2d pot (%2d,%2d) h%2d : %d cells 3..6 units higher within r<=6; nearest %s' % (mid, int(r['Index']), tx, ty, here, len(found), found[:3]))
