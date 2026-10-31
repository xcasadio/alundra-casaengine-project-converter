"""For every native magic pot (map programs excluded), the cell height at its tile and the heights of the walkable cells around it (read-only census). Heights are the cell 'height' byte of AlundraCells."""
import sys, json, glob, os, re, collections
sys.stdout.reconfigure(encoding='utf-8')
sys.path.insert(0, r'C:/Users/casad/AppData/Local/Temp/claude/D--development-repo-alundra-casaengine-project-converter/b00d1a72-420d-4acc-ab34-0c25fbdad3a1/scratchpad/t2-feedback/h3c-beans/tools/corpus')
import m
MAPS = [12,14,15,17,60,77,139,144,145,342,356,380,407,431,439,447]
for mid in MAPS:
    mp = m.Map(mid)
    for r in mp.records:
        if 'Pot magique' not in r.get('EntityName', ''): continue
        x, y, h = int(r['XPos']), int(r['YPos']), int(r['Height'])
        tx, ty = x // 2, y // 2
        c = int(r['EventCodesC_TickIndex'])
        # window of cells around, radius 8
        hs = collections.Counter()
        walk = collections.Counter()
        hi_near = []
        for dy in range(-8, 9):
            for dx in range(-8, 9):
                cx, cy = tx + dx, ty + dy
                if 0 <= cx < mp.W and 0 <= cy < mp.H:
                    hh = mp.cell('height', cx, cy)
                    wk = mp.cell('walkability', cx, cy)
                    hs[hh] += 1
        here = mp.cell('height', tx, ty)
        print('map %3d rec %2d tile (%2d,%2d) recH %2d cellH %s progC %d | heights in r<=8: %s' % (mid, int(r['Index']), tx, ty, h, here, c, dict(sorted(hs.items()))))
